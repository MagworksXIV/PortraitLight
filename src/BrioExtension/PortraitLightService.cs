// SPDX-License-Identifier: GPL-3.0-only
// Portrait Light modifications, 2026; release notices updated 2026-12-13; window replaced by the Portrait Light tab 2026-12-17.
using Brio.Capabilities.Posing;
using Brio.Core;
using Brio.Entities;
using Brio.Entities.Actor;
using Brio.Entities.Camera;
using Brio.Entities.World;
using Brio.Game.Camera;
using Brio.Game.GPose;
using Brio.Game.Posing;
using Brio.Game.World;
using Brio.Game.World.Interop;
using Brio.Services.Models;
using Dalamud.Bindings.ImGui;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;
using PortraitLight.Core;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Text.Json;
using JsonSerializer = System.Text.Json.JsonSerializer;
using System.Threading;
using System.Threading.Tasks;

namespace Brio.PortraitLight;

// Source integration intentionally uses Brio services; it is not an undocumented IPC client.
public sealed unsafe class PortraitLightService : IPortraitLightModel, IDisposable
{
    private readonly IFramework framework;
    private readonly EntityManager entities;
    private readonly LightingService lighting;
    private readonly CameraService cameras;
    private readonly VirtualCameraManager virtualCameras;
    private VirtualCamera? lastReferenceCamera;
    private int cameraSettleFrames;
    private readonly GPoseService gpose;
    private readonly List<LightEntity> owned = [];
    private readonly Dictionary<string,bool> enabledRoles = new(StringComparer.Ordinal) { ["Key"]=true,["Fill"]=true,["Rim"]=true };
    private sealed record LightState(LightDTO Dto,FalloffType Falloff,LightFlags Flags,LampLook? Asked);
    // What the rig last asked of each lamp. A lamp that looks different was edited by hand.
    private readonly Dictionary<LightEntity,(string Role,LampLook Look)> asked = [];
    private readonly Stack<LightState[]> history = [];
    private ActorEntity? subject;
    private readonly HashSet<ActorEntity> group = [];
    private bool groupMode;
    private Settings settings = new();
    private bool presetsRead, follow, hidden, disposed, manual;
    private Vector3 manualTarget;
    private float manualSize = 1.7f;
    private string status = "Choose a character and a style, then click Auto Light.";
    private string presetName = "My portrait";
    private string[] presets = [];
    private readonly string presetDirectory;
    private readonly string? legacyPresetDirectory;
    private Rig? lastRig;
    private DateTime nextFollow;
    private readonly SceneColorSampler sampler;
    private readonly CancellationTokenSource colorLifetime = new();
    private Task<ScenePalette>? colorTask;
    private ScenePalette? palette;
    private ActorEntity? paletteSubject;
    private ActorEntity? pendingSubject;
    private bool pendingManual;
    private bool paletteManual;
    private int colorGeneration, pendingGeneration;
    private uint mainViewport;
    private float viewportAspect=16f/9;
    private bool showSampleGuides;
    private ColorSampleMask? sampleMask;
    private string colorStatus="Enable Auto Color, then sample the scene.";
    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true };

    public PortraitLightService(IDalamudPluginInterface pi, IFramework framework,
        EntityManager entities, LightingService lighting, CameraService cameras, GPoseService gpose,
        ITextureProvider textures,ITextureReadbackProvider readback,VirtualCameraManager virtualCameras)
    {
        this.framework=framework; this.entities=entities;
        this.lighting=lighting; this.cameras=cameras; this.gpose=gpose;
        this.virtualCameras=virtualCameras;
        sampler=new SceneColorSampler(textures,readback);
        presetDirectory = Path.Combine(pi.GetPluginConfigDirectory(), "presets");
        legacyPresetDirectory = PluginIdentity.LegacyPresetDirectory(pi.GetPluginConfigDirectory());
        framework.Update += Update;
    }
    private void Run(Action action)
    {
        if (disposed) return;
        _ = framework.RunOnFrameworkThread(() => {
            if (disposed) return;
            try { action(); }
            catch (Exception ex) { follow=false; status=ex.Message; Brio.Log.Error(ex,"Portrait Light operation failed"); }
        });
    }
    private void Update(IFramework _)
    {
        if (!gpose.IsGPosing) { owned.Clear(); asked.Clear(); history.Clear(); subject=null;group.Clear();groupMode=false; follow=false; hidden=false; palette=null; colorGeneration++;lastReferenceCamera=null;cameraSettleFrames=0;return; }
        if(group.RemoveWhere(x=>!entities.TransformableEntities.Contains(x))>0) {
            InvalidateColors();Clear();status="A group member was removed. Review group members and recalculate.";
        }
        if(!ReferenceEquals(lastReferenceCamera,virtualCameras.CurrentCamera))
        {
            lastReferenceCamera=virtualCameras.CurrentCamera;cameraSettleFrames=3;
            palette=null;colorGeneration++;follow=false;
            status="Reference camera changed. Click Auto Light to recalculate for this view.";
            colorStatus="Camera changed. Auto Light will sample this camera's view.";
        }
        if(cameraSettleFrames>0) cameraSettleFrames--;
        if(colorTask is {IsCompleted:true})
        {
            var completed=colorTask; colorTask=null;
            try {
                var result=completed.GetAwaiter().GetResult();
                if(pendingGeneration==colorGeneration && settings.AutoColor && ReferenceEquals(pendingSubject,subject) && pendingManual==manual) {
                    palette=result;paletteSubject=subject;paletteManual=manual;
                    colorStatus=$"Sampled {result.CharacterSamples} character and {result.BackgroundSamples} background pixels. Palette locked until resampled.";
                    Apply(false,true);
                }
            } catch(Exception ex) {follow=false;colorStatus="Scene sampling failed: "+ex.Message;}
        }
        if(palette!=null && (!ReferenceEquals(paletteSubject,subject) || paletteManual!=manual)) {palette=null;colorGeneration++;}
        // Check managed entity membership before touching an actor or light that may have been deleted.
        if (subject != null && !entities.TransformableEntities.Contains(subject)) { Clear(); subject=null; follow=false; status="Subject was removed. Select another actor."; }
        owned.RemoveAll(x => !entities.TransformableEntities.Contains(x));
        if (follow && owned.Count>0 && DateTime.UtcNow>=nextFollow && settings.Alignment != Alignment.World)
        {
            nextFollow=DateTime.UtcNow.AddMilliseconds(150);
            Run(() => Apply(false, false));
        }
    }
    private Subject ReadSubject(ActorEntity actor)
    {
        if (!entities.TransformableEntities.Contains(actor)) throw new InvalidOperationException("Subject is no longer in this scene.");
        if (manual) return new(manualTarget, Quaternion.Identity, manualTarget - Vector3.UnitY*manualSize*.5f, manualSize) { HasFace=false };
        if (!actor.TryGetCapability<SkeletonPosingCapability>(out var skeleton)) throw new InvalidOperationException("No skeleton available. Enable Manual target.");
        var bone=skeleton.GetBone("j_kao", PoseInfoSlot.Character);
        if (bone == null || !bone.Skeleton.IsValid) throw new InvalidOperationException("No head bone available. Enable Manual target.");
        var cb=bone.Skeleton.CharacterBase;
        if (cb == null) throw new InvalidOperationException("Character model is unavailable.");
        bone.Skeleton.UpdateCachedTransforms();
        Vector3 scale=(Vector3)cb->CharacterBase.DrawObject.Object.Scale * cb->ScaleFactor;
        Quaternion rotation=cb->CharacterBase.DrawObject.Object.Rotation;
        Vector3 body=cb->CharacterBase.DrawObject.Object.Position;
        var matrix=Matrix4x4.CreateScale(scale)*Matrix4x4.CreateFromQuaternion(rotation)*Matrix4x4.CreateTranslation(body);
        var head=Vector3.Transform(bone.LastTransform.Position,matrix);
        // Use the current skeleton bounds, including actor scale, rather than a fixed race height.
        var positions=bone.Skeleton.Bones.Select(b=>Vector3.Transform(b.LastTransform.Position,matrix)).ToArray();
        var min=head; var max=head;
        foreach(var p in positions) { min=Vector3.Min(min,p); max=Vector3.Max(max,p); }
        float size=Math.Clamp(Vector3.Distance(min,max),.3f,8);
        return new(head, HeadAxes.ToRig(rotation*bone.LastTransform.Rotation),body,size);
    }
    private ActorEntity[] AvailableSubjects() => entities.TransformableEntities.OfType<ActorEntity>()
        .OrderBy(x => x.GameObject.ObjectIndex).ToArray();
    private ActorEntity[] BrioSelectedSubjects() => entities.SelectedEntities
        .Select(id => entities.TryGetEntity(id, out var entity) ? entity as ActorEntity : null)
        .OfType<ActorEntity>().ToArray();
    private void ResolveSubject() => subject = SubjectSelection.Resolve(AvailableSubjects(), subject, BrioSelectedSubjects());
    private ActorEntity[] ActiveTargets() => groupMode && !manual
        ? group.OrderBy(x=>ReferenceEquals(x,subject)?0:1).ThenBy(x=>x.GameObject.ObjectIndex).ToArray()
        : subject==null?[]:[subject];
    private bool HasTarget => manual || (groupMode ? group.Count>0 : subject!=null);
    private void InvalidateColors() {palette=null;sampleMask=null;colorGeneration++;follow=false;}
    private CameraEntity[] AvailableCameras()
    {
        var result=virtualCameras.GetAllCameras().ToList();
        var defaultCamera=virtualCameras.GetDefaultCamera();
        if(defaultCamera!=null) result.Add(defaultCamera);
        return result.Where(x=>entities.TryGetEntity(x.Id,out var found)&&ReferenceEquals(found,x))
            .Distinct().OrderBy(x=>x.CameraID).ToArray();
    }
    private static string ActorLabel(ActorEntity actor) => $"{actor.FriendlyName} [Actor {actor.GameObject.ObjectIndex}]";
    private static string CameraLabel(CameraEntity camera) => $"{camera.FriendlyName} [ID {camera.CameraID}, {camera.CameraType}]";
    private void Apply(bool select, bool snapshot)
    {
        if (!gpose.IsGPosing) { status="Enter GPose first."; return; }
        if(cameraSettleFrames>0) {status="Camera is switching. Click Auto Light once the new view is visible.";return;}
        if (select) ResolveSubject();
        if (!HasTarget) { status=groupMode?"Choose at least one group member.":"Choose a character to light."; follow=false; return; }
        var scenes=manual
            ? new[]{new Subject(manualTarget,Quaternion.Identity,manualTarget-Vector3.UnitY*manualSize*.5f,manualSize){HasFace=false}}
            : ActiveTargets().Select(ReadSubject).ToArray();
        var camera=cameras.GetCurrentCamera();
        if (camera == null || !Matrix4x4.Invert(camera->GetViewMatrix(),out var inverse)) throw new InvalidOperationException("Active camera is unavailable.");
        // Only on Auto Light: pick the side that shows the pattern, or keeps the key off the nose. Mirror still switches it afterwards.
        if(select && Lighting.AutoMirror(scenes[0],inverse.Translation,settings) is bool side) settings.Mirror=side;
        var rig=GroupLighting.Calculate(scenes,inverse.Translation,Vector3.TransformNormal(Vector3.UnitY,inverse),settings);
        if(settings.AutoColor)
        {
            if(palette==null || !ReferenceEquals(paletteSubject,subject) || paletteManual!=manual)
            { BeginColorSample(scenes,camera->GetViewMatrix()*camera->GetProjectionMatrix(),inverse);return; }
            rig=AutoColor.Apply(rig,palette,settings.AutoColorStrength);
        }
        if (snapshot) Snapshot();
        ApplyRig(rig);
        lastRig=rig;
        status=$"{(manual ? "Manual target" : groupMode?$"Group ({scenes.Length} actors)":subject!.FriendlyName)}: {settings.Style}. Adjust while viewing the actual shadows.";
    }
    private void BeginColorSample(Subject[] scenes,Matrix4x4 viewProjection,Matrix4x4 inverse)
    {
        if(colorTask!=null) {colorStatus="Sampling the scene…";return;}
        var segments=new List<SampleSegment>();
        Vector3 right=Vector3.Normalize(Vector3.TransformNormal(Vector3.UnitX,inverse));
        void Add(Vector3 a,Vector3 b,float worldRadius)
        {
            if(!ColorSampleMask.Project(a,viewProjection,out var ua)||!ColorSampleMask.Project(b,viewProjection,out var ub)) return;
            var center=(a+b)*.5f;
            if(!ColorSampleMask.Project(center,viewProjection,out var uc)||!ColorSampleMask.Project(center+right*worldRadius,viewProjection,out var edge)) return;
            var delta=edge-uc;delta.X*=viewportAspect;
            float radius=Math.Clamp(delta.Length(),.009f,.18f);
            segments.Add(new(ua,ub,radius));
        }
        // Sample along core body bones; an all-bones bounding rectangle can fill
        // the viewport when limbs are offscreen or the camera is rolled.
        foreach(var pair in ActiveTargets().Zip(scenes))
        if(!manual && pair.First.TryGetCapability<SkeletonPosingCapability>(out var skeleton))
        {
            var bone=skeleton.GetBone("j_kao",PoseInfoSlot.Character);
            if(bone!=null) {
                var cb=bone.Skeleton.CharacterBase;
                if(cb!=null) {
                    var matrix=Matrix4x4.CreateScale((Vector3)cb->CharacterBase.DrawObject.Object.Scale*cb->ScaleFactor)*
                        Matrix4x4.CreateFromQuaternion(cb->CharacterBase.DrawObject.Object.Rotation)*
                        Matrix4x4.CreateTranslation(cb->CharacterBase.DrawObject.Object.Position);
                    foreach(var b in bone.Skeleton.Bones)
                    {
                        bool torso=b.Name.StartsWith("j_sebo_",StringComparison.Ordinal)||b.Name=="j_kosi";
                        bool head=b.Name=="j_kao";
                        bool limb=b.Name.StartsWith("j_ude_",StringComparison.Ordinal)||b.Name.StartsWith("j_asi_",StringComparison.Ordinal)||b.Name.StartsWith("j_sako_",StringComparison.Ordinal)||b.Name.StartsWith("j_te_",StringComparison.Ordinal);
                        if(!torso&&!head&&!limb) continue;
                        var p=Vector3.Transform(b.LastTransform.Position,matrix);
                        var parent=b.Parent==null?p:Vector3.Transform(b.Parent.LastTransform.Position,matrix);
                        Add(parent,p,pair.Second.Size*(torso?.065f:head?.055f:.022f));
                    }
                }
            }
        }
        if(segments.Count==0) foreach(var scene in scenes) Add(scene.Head,scene.Body,scene.Size*.05f);
        sampleMask=new(null,segments.ToArray(),viewportAspect);
        if(!sampleMask.IsUsable || mainViewport==0) {colorStatus="No visible body segments. Check the sampling guides and framing.";return;}
        pendingGeneration=++colorGeneration;
        pendingSubject=subject;pendingManual=manual;
        colorStatus="Sampling character and background from the game frame…";
        colorTask=sampler.Sample(mainViewport,sampleMask,settings.ColorMode,colorLifetime.Token);
    }
    private void ApplyRig(Rig rig)
    {
        owned.RemoveAll(x=>!entities.TransformableEntities.Contains(x));
        while(owned.Count>rig.Lamps.Length) {
            var extra=owned[^1];owned.RemoveAt(owned.Count-1);asked.Remove(extra);
            if(extra.GameLight.IsValid) lighting.Destroy(extra.GameLight);
        }
        for(int i=0;i<rig.Lamps.Length;i++)
        {
            var lamp=rig.Lamps[i];
            // Lamps spawn as point lights. A lamp the user switched to Spot or Flat keeps that type, its cone
            // and its texture; every lamp faces the subject (+Z, as Brio draws a spot cone) so a spot lights the face.
            var type=LightType.PointLight; float angle=90, falloffAngle=1, range=lamp.Range; string? texture=null;
            var wanted=new LampLook(LightColorEncoding.ToEngine(lamp.Color),lamp.Intensity); var look=wanted;
            if(i<owned.Count && owned[i].GameLight.IsValid && owned[i].GameLight.GameLight->RenderLight!=null) {
                var current=owned[i].GameLight.GameLight->RenderLight;
                if(current->EmissionType is LightType.SpotLight or LightType.FlatLight) {
                    type=current->EmissionType; angle=current->SpotLightAngleDegrees; falloffAngle=current->AngularFalloffDegrees;
                }
                texture=lighting.GetLightTexturePath(owned[i].GameLight.GameLight);
                // Live follow runs this several times a second; a color or brightness picked by hand has to survive it.
                look=LampLook.Resolve(Asked(owned[i],lamp.Role),new(current->Color,current->Intensity),wanted);
                // Keep a range that was raised to reach the whole texture.
                if(texture!=null && type==LightType.SpotLight) range=Math.Max(range,current->Range);
            }
            var dto=new LightDTO { FriendlyName=$"Portrait Light / {lamp.Role}", LightType=type,
                Transform=new Transform { Position=lamp.Position,Rotation=LampAim.Toward(lamp.Position,rig.Target,rig.Up),Scale=Vector3.One },
                Color=look.Color,Intensity=look.Intensity,Range=range,Falloff=1,LightAngle=angle,FalloffAngle=falloffAngle,
                CharacterShadowRange=110,ShadowPlaneNear=lamp.ShadowNear,ShadowPlaneFar=Math.Max(17,range), IsVisible=!hidden,
                TexturePath=texture };
            if (i>=owned.Count) owned.Add(lighting.SpawnPortraitLight(dto));
            else lighting.LoadLightFromDTO(dto,owned[i]);
            owned[i].RawName=dto.FriendlyName;
            asked[owned[i]]=(lamp.Role,wanted);
            owned[i].GameLight.SetVisibility(!hidden && enabledRoles.GetValueOrDefault(lamp.Role,true));
            if(owned[i].GameLight.GameLight->RenderLight!=null) {
                var render=owned[i].GameLight.GameLight->RenderLight;
                render->FalloffType=lamp.Falloff switch {LightFalloff.Cubic=>FalloffType.Cubic,LightFalloff.Linear=>FalloffType.Linear,_=>FalloffType.Quadratic};
                // A shadowed fill would draw a second nose shadow, so fill never casts one.
                if(lamp.CastsShadow || (settings.CharacterShadows && lamp.Role!="Fill")) render->LightFlags|=LightFlags.CharaShadow;
                else render->LightFlags&=~LightFlags.CharaShadow;
                owned[i].GameLight.Update();
            }
        }
    }
    private LampLook? Asked(LightEntity lamp,string role) => asked.TryGetValue(lamp,out var x) && x.Role==role ? x.Look : null;
    private void Snapshot()
    {
        if(history.Count>=20) history.Clear();
        history.Push(owned.Where(x=>entities.TransformableEntities.Contains(x)).Select(x=>{
            var dto=lighting.SaveLightDTO(x.GameLight,Vector3.Zero);
            if(dto != null) {dto.IsVisible=x.GameLight.IsVisible;dto.FriendlyName=x.RawName;}
            var render=x.GameLight.IsValid?x.GameLight.GameLight->RenderLight:null;
            return dto!=null && render!=null?new LightState(dto,render->FalloffType,render->LightFlags,Asked(x,RoleOf(x))):null;
        }).OfType<LightState>().ToArray());
    }
    private void Clear()
    {
        foreach(var x in owned.ToArray())
            if(entities.TransformableEntities.Contains(x) && x.GameLight.IsValid) lighting.Destroy(x.GameLight);
        owned.Clear(); asked.Clear(); lastRig=null;
    }
    private void Undo()
    {
        follow=false;
        if(history.Count==0) return;
        var old=history.Pop(); Clear();
        for(int i=0;i<old.Length;i++) {
            var state=old[i];var entity=lighting.SpawnPortraitLight(state.Dto);owned.Add(entity);enabledRoles[RoleOf(entity)]=state.Dto.IsVisible;
            if(state.Asked is { } look) asked[entity]=(RoleOf(entity),look);
            if(entity.GameLight.GameLight->RenderLight!=null) {
                entity.GameLight.GameLight->RenderLight->FalloffType=state.Falloff;
                entity.GameLight.GameLight->RenderLight->LightFlags=state.Flags;
                entity.GameLight.Update();
            }
        }
        hidden=false;
        status="Restored previous Portrait Light rig. Follow paused.";
    }
    private void RefreshPresets()
    {
        Directory.CreateDirectory(presetDirectory);
        presets=Directory.GetFiles(presetDirectory,"*.json").Select(Path.GetFileNameWithoutExtension).OfType<string>().Order().ToArray();
    }
    private void ImportLegacyPresets()
    {
        var result=PresetImport.CopyMissing(legacyPresetDirectory,presetDirectory);
        RefreshPresets();
        status=result.Copied+result.AlreadyPresent+result.Rejected==0
            ? "No presets from an earlier Portrait Light build were found."
            : $"Imported {result.Copied} preset(s); {result.AlreadyPresent} already here; {result.Rejected} unreadable. The originals were not changed.";
    }
    private void SavePreset()
    {
        settings.Validate();
        if(string.IsNullOrWhiteSpace(presetName) || presetName.Length>80 || presetName.IndexOfAny(Path.GetInvalidFileNameChars())>=0 || presetName is "." or "..")
            throw new ArgumentException("Use a valid preset name of 1–80 characters.");
        Directory.CreateDirectory(presetDirectory);
        string path=Path.Combine(presetDirectory,presetName+".json");
        File.WriteAllText(path+".tmp",JsonSerializer.Serialize(settings,Json)); File.Move(path+".tmp",path,true);
        RefreshPresets(); status="Preset saved.";
    }
    // ---- The model behind the Portrait Light tab (Ui/PortraitLightPanel.cs) ----
    private ActorEntity[] available=[];
    private CameraEntity[] cameraChoices=[];
    private bool dragging;

    public bool InGPose => gpose.IsGPosing;
    bool IPortraitLightModel.HasTarget => HasTarget;
    public string Status => status;
    Settings IPortraitLightModel.Settings => settings;
    public string[] Subjects { get; private set; } = [];
    public int SubjectIndex { get; private set; } = -1;
    public GroupRow[] Group { get; private set; } = [];
    public string[] Cameras { get; private set; } = [];
    public int CameraIndex { get; private set; } = -1;
    public LampRow[] Lamps { get; private set; } = [];
    private LightEntity[] lampEntities=[];
    // The diagram shows the colors the lamps really have.
    public Rig? Rig => owned.Count==0 || lastRig==null ? null : lastRig.Lamps.Length!=Lamps.Length ? lastRig
        : lastRig with { Lamps=lastRig.Lamps.Zip(Lamps,(lamp,row)=>lamp with { Color=row.Color }).ToArray() };
    public bool HasRig => owned.Count>0;
    public bool CanUndo => history.Count>0;
    public bool Hidden => hidden;
    public bool Follow { get => follow; set => follow=value; }
    public string ColorStatus => colorStatus;
    public ScenePalette? Palette => palette;
    public bool ShowSampleGuides { get => showSampleGuides; set => showSampleGuides=value; }
    public string[] Presets => presets;

    public void Refresh()
    {
        if(!presetsRead) { presetsRead=true; Run(RefreshPresets); }
        if(!gpose.IsGPosing)
        {
            available=[];cameraChoices=[];lampEntities=[];Subjects=[];Group=[];Cameras=[];Lamps=[];SubjectIndex=CameraIndex=-1;
            return;
        }
        try
        {
            var viewport=ImGui.GetMainViewport();
            mainViewport=viewport.ID;
            viewportAspect=viewport.Size.X/Math.Max(1,viewport.Size.Y);

            available=AvailableSubjects();
            ResolveSubject();
            Subjects=available.Select(ActorLabel).ToArray();
            SubjectIndex=subject==null?-1:Array.IndexOf(available,subject);
            Group=available.Select(x=>new GroupRow(ActorLabel(x),group.Contains(x))).ToArray();

            cameraChoices=AvailableCameras();
            Cameras=cameraChoices.Select(CameraLabel).ToArray();
            CameraIndex=Array.FindIndex(cameraChoices,x=>ReferenceEquals(x.VirtualCamera,virtualCameras.CurrentCamera));

            lampEntities=owned.Where(x=>entities.TransformableEntities.Contains(x)).ToArray();
            Lamps=lampEntities.Select(ReadLamp).ToArray();
            if(settings.AutoColor && showSampleGuides) DrawSampleGuides();
        }
        catch(Exception ex) {status=ex.Message;follow=false;}
    }
    private LampRow ReadLamp(LightEntity x)
    {
        var render=x.GameLight.IsValid ? x.GameLight.GameLight->RenderLight : null;
        if(render==null) return new(RoleOf(x),"Not available",Vector3.Zero,false,false);
        bool edited=Asked(x,RoleOf(x)) is { } look && !look.Matches(new(render->Color,render->Intensity));
        string type=render->EmissionType switch { LightType.SpotLight=>"Spot",LightType.FlatLight=>"Flat",LightType.PointLight=>"Point",_=>"Light" };
        return new(RoleOf(x),$"{type}, intensity {render->Intensity:0.00}",LightColorEncoding.ToDisplay(render->Color),x.GameLight.IsVisible,edited);
    }
    private void DrawSampleGuides()
    {
        if(sampleMask==null) return;
        var vp=ImGui.GetMainViewport();var draw=ImGui.GetForegroundDrawList();
        foreach(var s in sampleMask.Segments) {
            var a=vp.Pos+s.Start*vp.Size;var b=vp.Pos+s.End*vp.Size;
            draw.AddLine(a,b,0x8866ff66,s.Radius*vp.Size.Y*2);
            draw.AddCircleFilled(a,s.Radius*vp.Size.Y,0x8866ff66);draw.AddCircleFilled(b,s.Radius*vp.Size.Y,0x8866ff66);
        }
    }

    public void SelectSubject(int index)
    {
        if((uint)index<(uint)available.Length) ChooseSubject(available[index]);
    }
    public void UseBrioSelection()
    {
        var selected=SubjectSelection.Resolve(available,(ActorEntity?)null,BrioSelectedSubjects());
        if(selected==null) status="Select a character in the Scene tab first.";
        else ChooseSubject(selected);
    }
    /// <summary>Points the tab at one character, from the shortcut on a character in Scene.</summary>
    public void LightCharacter(ActorEntity actor)
    {
        manual=false;groupMode=false;
        ChooseSubject(actor);
    }
    private void ChooseSubject(ActorEntity actor)
    {
        subject=actor;follow=false;palette=null;colorGeneration++;
        status=$"Subject: {actor.FriendlyName}. Click {(HasRig?"Recalculate":"Auto Light")} to apply.";
    }
    public bool GroupMode
    {
        get => groupMode;
        set {
            groupMode=value;
            if(groupMode && group.Count==0 && subject!=null) group.Add(subject);
            InvalidateColors();status=groupMode?"Check who is in the group, then apply.":"Lighting one character. Apply to update.";
        }
    }
    public void SetGroupMember(int index,bool member)
    {
        if((uint)index>=(uint)available.Length) return;
        if(!member) group.Remove(available[index]);
        else if(group.Count<GroupLighting.MaximumSubjects) group.Add(available[index]);
        InvalidateColors();status="Group changed. Apply to update.";
    }
    public void SelectCamera(int index)
    {
        if((uint)index>=(uint)cameraChoices.Length) return;
        var choice=cameraChoices[index];
        Run(()=>{
            if(!AvailableCameras().Contains(choice)) {status="That camera was removed. Choose another camera.";return;}
            if(ReferenceEquals(virtualCameras.CurrentCamera,choice.VirtualCamera)) return;
            follow=false;palette=null;colorGeneration++;cameraSettleFrames=3;
            virtualCameras.SelectCamera(choice.VirtualCamera);
            status=$"Switched to {CameraLabel(choice)}. Apply once the view is ready.";
        });
    }
    public bool Manual { get => manual; set { manual=value;palette=null;colorGeneration++;SettingsChanged(false); } }
    public Vector3 ManualTarget { get => manualTarget; set => manualTarget=value; }
    public float ManualSize { get => manualSize; set => manualSize=value; }

    public void SampleColors() {palette=null;colorGeneration++;Run(()=>Apply(true,true));}
    public void LoadRecipe() {settings=Lighting.Recipe(settings.Style);InvalidateColors();SettingsChanged(false);}
    void IPortraitLightModel.InvalidateColors() => InvalidateColors();
    public void SettingsChanged(bool drag)
    {
        bool snapshot=!(drag && dragging);
        dragging=drag;
        if(owned.Count>0) Run(()=>Apply(false,snapshot));
    }
    public void EndDrag() => dragging=false;

    public void AutoLight() => Run(()=>Apply(true,true));
    public void ToggleHidden() => Run(()=> {
        hidden=!hidden;
        foreach(var x in owned) if(entities.TransformableEntities.Contains(x)) x.GameLight.SetVisibility(!hidden && enabledRoles.GetValueOrDefault(RoleOf(x),true));
    });
    void IPortraitLightModel.Undo() => Run(Undo);
    public void Remove() => Run(()=>{Snapshot();follow=false;Clear();status="Lights removed. Undo brings them back.";});

    public void SetLampEnabled(int index,bool enabled)
    {
        if((uint)index>=(uint)lampEntities.Length) return;
        var lamp=lampEntities[index];string role=RoleOf(lamp);
        Run(()=>{enabledRoles[role]=enabled;if(entities.TransformableEntities.Contains(lamp)) lamp.GameLight.SetVisibility(enabled && !hidden);});
    }
    public void ResetLamp(int index)
    {
        if((uint)index>=(uint)lampEntities.Length) return;
        var lamp=lampEntities[index];
        Run(()=>{Snapshot();asked.Remove(lamp);Apply(false,false);});
    }
    public void SelectLamp(int index)
    {
        if((uint)index<(uint)lampEntities.Length && entities.TransformableEntities.Contains(lampEntities[index])) entities.SetSelectedEntity(lampEntities[index].Id);
    }

    void IPortraitLightModel.SavePreset(string name) {presetName=name;Run(SavePreset);}
    public void LoadPreset(int index)
    {
        if((uint)index>=(uint)presets.Length) return;
        string name=presets[index];
        Run(()=>{
            var loaded=JsonSerializer.Deserialize<Settings>(File.ReadAllText(Path.Combine(presetDirectory,name+".json"))) ?? throw new ArgumentException("Empty preset.");
            loaded.Validate(); settings=loaded;InvalidateColors();status=$"Loaded preset {name}."; if(owned.Count>0) Apply(false,true);
        });
    }
    public void ImportOlderPresets() => Run(ImportLegacyPresets);
    public void OpenLink(string url) => System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo { FileName=url,UseShellExecute=true });

    private static string RoleOf(LightEntity entity) => entity.RawName[(entity.RawName.LastIndexOf('/')+1)..].Trim();
    public void Dispose()
    {
        if(disposed) return;
        disposed=true;follow=false;colorLifetime.Cancel();colorLifetime.Dispose();framework.Update-=Update;
        Clear();
    }
}
