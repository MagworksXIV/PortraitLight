// SPDX-License-Identifier: GPL-3.0-only
// Portrait Light modifications, 2026; release notices updated 2026-12-13.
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
using Dalamud.Game.Command;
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
public sealed unsafe class PortraitLightService : IDisposable
{
    private readonly IDalamudPluginInterface pi;
    private readonly ICommandManager commands;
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
    private sealed record LightState(LightDTO Dto,FalloffType Falloff,LightFlags Flags);
    private readonly Stack<LightState[]> history = [];
    private ActorEntity? subject;
    private readonly HashSet<ActorEntity> group = [];
    private bool groupMode;
    private Settings settings = new();
    private bool open, follow, hidden, disposed, manual;
    private Vector3 manualTarget;
    private float manualSize = 1.7f;
    private string status = "Choose a subject above, then click Auto Light.";
    private string presetName = "My portrait";
    private string selectedPreset = "";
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

    public PortraitLightService(IDalamudPluginInterface pi, ICommandManager commands, IFramework framework,
        EntityManager entities, LightingService lighting, CameraService cameras, GPoseService gpose,
        ITextureProvider textures,ITextureReadbackProvider readback,VirtualCameraManager virtualCameras)
    {
        this.pi=pi; this.commands=commands; this.framework=framework; this.entities=entities;
        this.lighting=lighting; this.cameras=cameras; this.gpose=gpose;
        this.virtualCameras=virtualCameras;
        sampler=new SceneColorSampler(textures,readback);
        presetDirectory = Path.Combine(pi.GetPluginConfigDirectory(), "presets");
        legacyPresetDirectory = PluginIdentity.LegacyPresetDirectory(pi.GetPluginConfigDirectory());
        commands.AddHandler("/portraitlight", new CommandInfo((_,_) => open=!open) { HelpMessage="Open Portrait Light automatic photography lighting." });
        pi.UiBuilder.Draw += Draw;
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
        if (!gpose.IsGPosing) { owned.Clear(); history.Clear(); subject=null;group.Clear();groupMode=false; follow=false; hidden=false; palette=null; colorGeneration++;lastReferenceCamera=null;cameraSettleFrames=0;return; }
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
        if (!HasTarget) { status=groupMode?"Choose at least one group member.":"Choose a character from Light target above."; follow=false; return; }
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
            var extra=owned[^1];owned.RemoveAt(owned.Count-1);
            if(extra.GameLight.IsValid) lighting.Destroy(extra.GameLight);
        }
        for(int i=0;i<rig.Lamps.Length;i++)
        {
            var lamp=rig.Lamps[i];
            // Lamps spawn as point lights. A lamp the user switched to Spot or Flat keeps that type, its cone
            // and its texture; every lamp faces the subject (+Z, as Brio draws a spot cone) so a spot lights the face.
            var type=LightType.PointLight; float angle=90, falloffAngle=1; string? texture=null;
            if(i<owned.Count && owned[i].GameLight.IsValid && owned[i].GameLight.GameLight->RenderLight!=null) {
                var current=owned[i].GameLight.GameLight->RenderLight;
                if(current->EmissionType is LightType.SpotLight or LightType.FlatLight) {
                    type=current->EmissionType; angle=current->SpotLightAngleDegrees; falloffAngle=current->AngularFalloffDegrees;
                }
                texture=lighting.GetLightTexturePath(owned[i].GameLight.GameLight);
            }
            var dto=new LightDTO { FriendlyName=$"Portrait Light / {lamp.Role}", LightType=type,
                Transform=new Transform { Position=lamp.Position,Rotation=LampAim.Toward(lamp.Position,rig.Target,rig.Up),Scale=Vector3.One },
                Color=LightColorEncoding.ToEngine(lamp.Color),Intensity=lamp.Intensity,Range=lamp.Range,Falloff=1,LightAngle=angle,FalloffAngle=falloffAngle,
                CharacterShadowRange=110,ShadowPlaneNear=lamp.ShadowNear,ShadowPlaneFar=Math.Max(17,lamp.Range), IsVisible=!hidden,
                TexturePath=texture };
            if (i>=owned.Count) owned.Add(lighting.SpawnPortraitLight(dto));
            else lighting.LoadLightFromDTO(dto,owned[i]);
            owned[i].RawName=dto.FriendlyName;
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
    private void Snapshot()
    {
        if(history.Count>=20) history.Clear();
        history.Push(owned.Where(x=>entities.TransformableEntities.Contains(x)).Select(x=>{
            var dto=lighting.SaveLightDTO(x.GameLight,Vector3.Zero);
            if(dto != null) {dto.IsVisible=x.GameLight.IsVisible;dto.FriendlyName=x.RawName;}
            var render=x.GameLight.IsValid?x.GameLight.GameLight->RenderLight:null;
            return dto!=null && render!=null?new LightState(dto,render->FalloffType,render->LightFlags):null;
        }).OfType<LightState>().ToArray());
    }
    private void Clear()
    {
        foreach(var x in owned.ToArray())
            if(entities.TransformableEntities.Contains(x) && x.GameLight.IsValid) lighting.Destroy(x.GameLight);
        owned.Clear(); lastRig=null;
    }
    private void Undo()
    {
        follow=false;
        if(history.Count==0) return;
        var old=history.Pop(); Clear();
        for(int i=0;i<old.Length;i++) {
            var state=old[i];var entity=lighting.SpawnPortraitLight(state.Dto);owned.Add(entity);enabledRoles[RoleOf(entity)]=state.Dto.IsVisible;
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
    private void Draw()
    {
        if(!open) return;
        ImGui.SetNextWindowSize(new Vector2(470,680),ImGuiCond.FirstUseEver);
        if(!ImGui.Begin($"Portrait Light {PluginIdentity.Release} — unofficial Brio build###portrait_light_window",ref open)) { ImGui.End(); return; }
        try
        {
            if(ImGui.CollapsingHeader("License, credits and source"))
            {
                ImGui.TextWrapped("Unofficial modified Brio build. Brio: Minmoose, Asgard and contributors. Portrait Light modifications: 2026, including release notices dated 2026-12-14.");
                ImGui.TextWrapped("Free software; modification and redistribution permitted under the applicable licenses. NO WARRANTY, including MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See LICENSE, NOTICE.md, CREDITS.md and LICENSES in this plugin folder.");
                ImGui.TextWrapped($"Brio declares GPLv3 and one of its source files declares AGPLv3. Both notices are kept and this build follows both; see NOTICE.md. Matching source: PortraitLight-source-{PluginIdentity.Release}.zip beside the binary download.");
                if(ImGui.Button("Source and releases")) OpenLink(PluginIdentity.RepositoryUrl+"/releases");
                ImGui.SameLine(); if(ImGui.Button("Report a problem")) OpenLink(PluginIdentity.IssuesUrl);
            }
            ImGui.TextWrapped("Choose a subject, choose a style, then Auto Light. Preview: visual calibration in-game is pending.");
            if(!gpose.IsGPosing) { ImGui.TextWrapped("Enter GPose to apply lights."); return; }
            var available=AvailableSubjects();
            ResolveSubject();
            bool subjectChanged=false;
            if(ImGui.BeginCombo("Light target",subject==null ? "Choose a character…" : ActorLabel(subject)))
            {
                foreach(var actor in available)
                {
                    if(ImGui.Selectable($"{ActorLabel(actor)}##portrait-subject-{actor.GameObject.ObjectIndex}",ReferenceEquals(subject,actor)))
                    {subject=actor;subjectChanged=true;}
                }
                ImGui.EndCombo();
            }
            if(ImGui.Button("Use Brio selection"))
            {
                subject=SubjectSelection.Resolve(available,(ActorEntity?)null,BrioSelectedSubjects());
                subjectChanged=true;
                status=subject == null ? "Choose a character from Light target; Brio has no selected actor." : $"Subject: {subject.FriendlyName}";
            }
            if(!manual && subject==null)
                ImGui.TextWrapped(available.Length==0 ? "No GPose actors found yet. Open Brio and wait for the scene to finish loading, or use Manual target." : "Choose the character to light from Light target above.");
            if(subjectChanged) {follow=false;palette=null;colorGeneration++;status=subject==null ? "Choose a subject above." : $"Subject: {subject.FriendlyName}. Click Auto Light to apply.";}
            ImGui.BeginDisabled(manual);
            if(ImGui.Checkbox("Group lighting",ref groupMode)) {
                if(groupMode && group.Count==0 && subject!=null) group.Add(subject);
                InvalidateColors();status="Review group members, then click Auto Light.";
            }
            if(groupMode) {
                ImGui.TextWrapped($"Choose up to {GroupLighting.MaximumSubjects} members. One shared rig covers the group; light spill affects nearby actors too. The selected Light target supplies character-relative orientation when included.");
                foreach(var actor in available) {
                    bool member=group.Contains(actor);
                    ImGui.BeginDisabled(!member && group.Count>=GroupLighting.MaximumSubjects);
                    if(ImGui.Checkbox($"{ActorLabel(actor)}##group-member",ref member)) {
                        if(member) group.Add(actor);else group.Remove(actor);
                        InvalidateColors();status="Group selection changed. Click Auto Light.";
                    }
                    ImGui.EndDisabled();
                }
            }
            ImGui.EndDisabled();
            var cameraChoices=AvailableCameras();
            var activeCamera=cameraChoices.FirstOrDefault(x=>ReferenceEquals(x.VirtualCamera,virtualCameras.CurrentCamera));
            if(ImGui.BeginCombo("Reference camera",activeCamera==null ? "Current rendered view" : CameraLabel(activeCamera)))
            {
                foreach(var choice in cameraChoices)
                    if(ImGui.Selectable($"{CameraLabel(choice)}##portrait-camera-{choice.CameraID}",ReferenceEquals(choice,activeCamera)))
                        Run(()=>{
                            if(!AvailableCameras().Contains(choice)) {status="That camera was removed. Choose another reference camera.";return;}
                            if(ReferenceEquals(virtualCameras.CurrentCamera,choice.VirtualCamera)) return;
                            follow=false;palette=null;colorGeneration++;cameraSettleFrames=3;
                            virtualCameras.SelectCamera(choice.VirtualCamera);
                            status=$"Switched to {CameraLabel(choice)}. Click Auto Light once the view is ready.";
                        });
                ImGui.EndCombo();
            }
            ImGui.TextWrapped("Reference camera switches Brio's active view. The rig targets one character or the checked group members. Placement below chooses its coordinate basis.");
            bool changed=false;
            mainViewport=ImGui.GetMainViewport().ID;
            viewportAspect=ImGui.GetMainViewport().Size.X/Math.Max(1,ImGui.GetMainViewport().Size.Y);
            bool autoColor=settings.AutoColor;
            if(ImGui.Checkbox("Auto Color from character + background",ref autoColor))
            {settings.AutoColor=autoColor;palette=null;colorGeneration++;changed=true;}
            if(settings.AutoColor)
            {
                int colorMode=(int)settings.ColorMode;
                if(ImGui.Combo("Color intention",ref colorMode,new[]{"Separate from background","Match sampled scene"},2)) {
                    settings.ColorMode=(ColorMode)colorMode;InvalidateColors();changed=true;
                }
                if(settings.ColorMode==ColorMode.MatchScene) ImGui.TextWrapped("Uses the sampled background hue for fill and rim. This matches visible surroundings; it does not detect or locate a torch, moon or other physical light source.");
                changed |= Slider("Auto Color strength",settings.AutoColorStrength,0,1,v=>settings.AutoColorStrength=v);
                if(ImGui.Button("Sample scene colors")) {palette=null;colorGeneration++;Run(()=>Apply(true,true));}
                ImGui.Checkbox("Show sampling guides (last sample)",ref showSampleGuides);
                if(showSampleGuides && sampleMask!=null) {
                    var vp=ImGui.GetMainViewport();var draw=ImGui.GetForegroundDrawList();
                    foreach(var s in sampleMask.Segments) {
                        var a=vp.Pos+s.Start*vp.Size;var b=vp.Pos+s.End*vp.Size;
                        draw.AddLine(a,b,0x8866ff66,s.Radius*vp.Size.Y*2);
                        draw.AddCircleFilled(a,s.Radius*vp.Size.Y,0x8866ff66);draw.AddCircleFilled(b,s.Radius*vp.Size.Y,0x8866ff66);
                    }
                }
                ImGui.TextWrapped(colorStatus);
                ImGui.TextWrapped("Samples the current game frame before plugin panels. Native game UI and other actors can affect the estimate. Palette stays fixed until resampled.");
                if(palette!=null) {
                    ImGui.ColorButton("Character sample",new Vector4(palette.Character,1));ImGui.SameLine();
                    ImGui.ColorButton("Background sample",new Vector4(palette.Background,1));ImGui.SameLine();
                    ImGui.ColorButton("Key color",new Vector4(palette.Key,1));ImGui.SameLine();
                    ImGui.ColorButton("Fill color",new Vector4(palette.Fill,1));ImGui.SameLine();
                    ImGui.ColorButton("Rim color",new Vector4(palette.Rim,1));
                }
            }
            int style=(int)settings.Style;
            if(ImGui.Combo("Lighting style",ref style,Enum.GetNames<Style>(),Enum.GetValues<Style>().Length)) {
                // Follow the new style's usual key height unless it was adjusted by hand.
                if(settings.Elevation==Lighting.DefaultElevation(settings.Style)) settings.Elevation=Lighting.DefaultElevation((Style)style);
                settings.Style=(Style)style; changed=true;
            }
            ImGui.TextWrapped(Lighting.Descriptions[style]);
            if(settings.Style is Style.NeonCyberpunk or Style.BlackAndAmber) {
                if(ImGui.Button("Load recommended recipe defaults")) {
                    settings=Lighting.Recipe(settings.Style);InvalidateColors();changed=true;
                }
                ImGui.TextWrapped("Recipe defaults use fixed colors with Auto Color off. Enable Auto Color to deliberately recolor the recipe.");
            }
            if(Lighting.IsFacePattern(settings.Style)) ImGui.TextWrapped("The key follows the face and always casts character shadows in this style, because the shadow of the nose draws the pattern."+(Lighting.PicksSide(settings.Style)?" Auto Light picks the side that faces the camera; use Mirror to switch.":"")+" If the pattern is faint, lower Fill amount and the GPose ambient light.");
            else if(settings.Style is Style.ThreePoint or Style.LowKey or Style.Cinematic && settings.Alignment==Alignment.Camera) ImGui.TextWrapped("When the head is turned, Auto Light moves the key to the side that keeps it off the nose; use Mirror to switch.");
            bool shadows=settings.CharacterShadows;
            if(ImGui.Checkbox("Character shadows (experimental)",ref shadows)) {settings.CharacterShadows=shadows;changed=true;}
            if(settings.CharacterShadows) ImGui.TextWrapped("Requests Brio's character-shadow flag. Actual point-light shadows depend on the renderer and require an in-game check.");
            int alignment=(int)settings.Alignment;
            if(ImGui.Combo("Placement mode",ref alignment,new[]{"Relative to reference camera","Relative to selected character","Fixed in world"},3)) { settings.Alignment=(Alignment)alignment; changed=true; }
            int framing=(int)settings.Framing;
            if(ImGui.Combo("Framing",ref framing,Enum.GetNames<Framing>(),3)) {settings.Framing=(Framing)framing; changed=true;}
            bool mirror=settings.Mirror;
            if(ImGui.Checkbox("Mirror left/right",ref mirror)) {settings.Mirror=mirror;changed=true;}
            changed |= Slider("Brightness",settings.Brightness,0,5,v=>settings.Brightness=v);
            changed |= Slider("Fill amount",settings.Fill,0,1,v=>settings.Fill=v);
            changed |= Slider("Rim strength",settings.Rim,0,2,v=>settings.Rim=v);
            changed |= Slider("Distance",settings.Distance,.25f,4,v=>settings.Distance=v);
            changed |= Slider("Key elevation",settings.Elevation,-30,80,v=>settings.Elevation=v);
            changed |= Slider("Warmth",settings.Warmth,-1,1,v=>settings.Warmth=v);
            changed |= Slider("Tint",settings.Tint,-1,1,v=>settings.Tint=v);
            if(ImGui.Checkbox("Manual target (world coordinates)",ref manual)) {changed=true;palette=null;colorGeneration++;}
            if(manual) { changed |= ImGui.InputFloat3("Target",ref manualTarget); changed |= ImGui.SliderFloat("Subject size",ref manualSize,.3f,8); }
            ImGui.BeginDisabled(!HasTarget);
            if(ImGui.Button("Auto Light / Recalculate")) Run(()=>Apply(true,true));
            ImGui.SameLine(); ImGui.Checkbox("Live follow",ref follow);
            ImGui.EndDisabled();
            ImGui.TextWrapped(status);
            if(settings.Alignment==Alignment.World) ImGui.TextWrapped("World placement stays fixed until recalculated.");
            if(ImGui.Button(hidden?"Show lighting":"Before / hide lighting")) Run(()=> {hidden=!hidden;for(int i=0;i<owned.Count;i++) if(entities.TransformableEntities.Contains(owned[i])) owned[i].GameLight.SetVisibility(!hidden && enabledRoles.GetValueOrDefault(RoleOf(owned[i]),true));});
            ImGui.SameLine(); if(ImGui.Button("Undo")) Run(Undo);
            ImGui.SameLine(); if(ImGui.Button("Restore / remove rig")) Run(()=>{Snapshot();follow=false;Clear();});
            foreach(var x in owned.ToArray())
            {
                if(!entities.TransformableEntities.Contains(x)) continue;
                bool enabled=x.GameLight.IsVisible;
                if(ImGui.Checkbox(x.RawName,ref enabled)) { bool value=enabled;string role=RoleOf(x);Run(()=>{enabledRoles[role]=value;if(entities.TransformableEntities.Contains(x)) x.GameLight.SetVisibility(value && !hidden);}); }
                if(x.GameLight.IsValid && x.GameLight.GameLight->RenderLight!=null)
                {
                    var render=x.GameLight.GameLight->RenderLight;
                    Vector3 actual=LightColorEncoding.ToDisplay(render->Color);
                    ImGui.ColorButton($"Applied color##{x.GameLight.Address}",new Vector4(actual,1));ImGui.SameLine();
                    ImGui.TextUnformatted($"Applied RGB {Rgb(actual)} | intensity {render->Intensity:0.00}");
                    ImGui.TextUnformatted($"Falloff: {render->FalloffType} | character shadows: {render->LightFlags.HasFlag(LightFlags.CharaShadow)}");
                    var expected=lastRig?.Lamps.FirstOrDefault(l=>x.RawName.EndsWith("/ "+l.Role,StringComparison.Ordinal));
                    if(expected!=null) ImGui.TextUnformatted($"Requested RGB {Rgb(expected.Color)}");
                }
            }
            Diagram();
            ImGui.Separator(); ImGui.InputText("Preset name",ref presetName,80);
            if(ImGui.Button("Save preset")) Run(SavePreset);
            ImGui.SameLine(); if(ImGui.Button("Refresh presets")) Run(RefreshPresets);
            ImGui.SameLine(); if(ImGui.Button("Import older presets")) Run(ImportLegacyPresets);
            if(ImGui.IsItemHovered()) ImGui.SetTooltip("Copies presets saved by Portrait Light 0.3 and earlier. Nothing is overwritten or removed.");
            if(ImGui.BeginCombo("Saved presets",selectedPreset))
            {
                foreach(var name in presets) if(ImGui.Selectable(name,name==selectedPreset)) selectedPreset=name;
                ImGui.EndCombo();
            }
            if(ImGui.Button("Load preset") && presets.Contains(selectedPreset)) Run(()=>{
                var loaded=JsonSerializer.Deserialize<Settings>(File.ReadAllText(Path.Combine(presetDirectory,selectedPreset+".json"))) ?? throw new ArgumentException("Empty preset.");
                loaded.Validate(); settings=loaded;InvalidateColors(); if(owned.Count>0) Apply(false,true);
            });
            ImGui.TextWrapped("Advanced: select these lights in Brio to edit each transform and engine property. Live follow or recalculation replaces manual edits. Fill is an engine intensity multiplier, not a measured exposure ratio.");
            ImGui.TextWrapped(status);
            if(changed && owned.Count>0) Run(()=>Apply(false,true));
        }
        catch(Exception ex) {status=ex.Message;follow=false;}
        finally { ImGui.End(); }
    }
    private static void OpenLink(string url) => System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo { FileName=url,UseShellExecute=true });
    private static bool Slider(string name,float value,float min,float max,Action<float> set)
    { if(!ImGui.SliderFloat(name,ref value,min,max)) return false;set(value);return true; }
    private static string Rgb(Vector3 color) => $"{MathF.Round(color.X*255):0}, {MathF.Round(color.Y*255):0}, {MathF.Round(color.Z*255):0}";
    private static string RoleOf(LightEntity entity) => entity.RawName[(entity.RawName.LastIndexOf('/')+1)..].Trim();
    private void Diagram()
    {
        if(lastRig==null) return;
        ImGui.TextUnformatted("Lighting diagram (top view; height omitted)");
        var p=ImGui.GetCursorScreenPos();var center=p+new Vector2(145,75);var draw=ImGui.GetWindowDrawList();
        draw.AddCircleFilled(center,7,0xffffffff);
        var right=Vector3.Normalize(Vector3.Cross(lastRig.Up,lastRig.Front));
        float max=lastRig.Lamps.Max(x=>Vector3.Distance(x.Position,lastRig.Target));
        foreach(var lamp in lastRig.Lamps) {
            var offset=(lamp.Position-lastRig.Target)/Math.Max(.01f,max)*55;
            var pos=center+new Vector2(Vector3.Dot(offset,right),-Vector3.Dot(offset,lastRig.Front));
            draw.AddLine(center,pos,0xff999999);draw.AddCircleFilled(pos,5,0xff66ccff);draw.AddText(pos+new Vector2(6,0),0xffffffff,lamp.Role);
        }
        ImGui.Dummy(new Vector2(300,150));
    }
    public void Dispose()
    {
        if(disposed) return;
        disposed=true;follow=false;colorLifetime.Cancel();colorLifetime.Dispose();pi.UiBuilder.Draw-=Draw;framework.Update-=Update;commands.RemoveHandler("/portraitlight");
        Clear();
    }
}

