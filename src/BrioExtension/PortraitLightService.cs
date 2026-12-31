// SPDX-License-Identifier: GPL-3.0-only
// Portrait Light modifications, 2026; release notices updated 2026-12-13; window replaced by the Portrait Light tab 2026-12-17.
using Brio.Capabilities.Posing;
using Brio.Core;
using Brio.Entities;
using Brio.Entities.Actor;
using Brio.Entities.Camera;
using Brio.Entities.World;
using Brio.Game.Actor.Extensions;
using Brio.Game.Camera;
using Brio.Game.GPose;
using Brio.Game.Posing;
using Brio.Game.World;
using Brio.Game.World.Interop;
using Brio.Game.WorldObjects;
using Brio.Services.Models;
using Brio.UI;
using Dalamud.Bindings.ImGui;
using Dalamud.Game.ClientState.Objects.Types;
using Dalamud.Game.Config;
using Dalamud.Interface;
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
    private sealed record LightState(LightDTO Dto,FalloffType Falloff,LightFlags Flags,LampGiven? Given);
    /// <summary>One step back: the lights as they were (none, before the first Auto Light) and the settings that made them.</summary>
    private sealed record UndoStep(LightState[] Lights,Settings Settings);
    private const int UndoSteps = 30;
    // What the rig last gave each lamp. A lamp that differs was edited by hand.
    private readonly Dictionary<LightEntity,LampGiven> given = [];
    private RigLayout? lastLayout;
    private bool layOut;
    // What Auto framing chose at the last Auto Light. It stays put until the next one, so nothing jumps while the camera moves.
    private Framing? autoFraming;
    private readonly BackdropStage stage;
    private readonly WaterStage water;
    private string waterStatus="";
    private int waterEffect;
    private float waterFreeze=Water.Effects[0].Freeze;
    private readonly SceneryPacks scenery;
    private BackdropView? stageView;
    private readonly CharacterOutlines outlines;
    private readonly PictureStudio pictures;
    private readonly CameraStudio camera;
    // The game's screen, measured while drawing; Auto Light again this many frames after the camera has moved.
    private Vector2 screen;
    private int relightIn;
    private readonly IGameGui gameGui;
    private readonly IUiBuilder drawing;
    private string backdropStatus="";
    private (bool Focus,float Width)? lastBeams;
    // Oldest first. The panel changes the settings before it reports the change, so the state from before each
    // frame's controls is kept here and is what a step goes back to.
    private readonly List<UndoStep> history = [];
    private Settings beforeChange = new();
    private Settings? sampleBefore;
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
    private string colorStatus="Not sampled yet.";
    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true };

    public PortraitLightService(IDalamudPluginInterface pi, IFramework framework,
        EntityManager entities, LightingService lighting, CameraService cameras, GPoseService gpose,
        ITextureProvider textures,ITextureReadbackProvider readback,VirtualCameraManager virtualCameras,WorldObjectService objects,IGameGui gameGui,SceneryPacks scenery,IGameConfig gameConfig,
        EnvironmentService environment)
    {
        this.environment=environment;
        this.framework=framework; this.entities=entities;
        this.lighting=lighting; this.cameras=cameras; this.gpose=gpose;
        this.virtualCameras=virtualCameras;
        stage=new(objects,lighting,entities);
        water=new(objects,entities);
        this.scenery=scenery;scenery.Changed+=SceneryChanged;
        sampler=new SceneColorSampler(textures,readback);
        this.gameGui=gameGui;
        outlines=new(entities);
        this.gameConfig=gameConfig;
        pictures=new(framework,textures,readback,()=>gpose.IsGPosing);
        camera=new(cameras,virtualCameras,textures);
        presetDirectory = Path.Combine(pi.GetPluginConfigDirectory(), "presets");
        legacyPresetDirectory = PluginIdentity.LegacyPresetDirectory(pi.GetPluginConfigDirectory());
        framework.Update += Update;
        drawing=pi.UiBuilder;
        drawing.Draw += DrawBorder;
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
        if (!gpose.IsGPosing) { LeaveAir(); camera.Forget(); relightIn=0; outlines.Forget(gameGui.GameUiHidden); stage.Forget(); water.Forget(); waterStatus=""; stageView=null; backdropStatus=""; autoFraming=null; owned.Clear(); given.Clear(); layOut=false; history.Clear(); sampleBefore=null; subject=null;group.Clear();groupMode=false; follow=false; hidden=false; palette=null; colorGeneration++;lastReferenceCamera=null;cameraSettleFrames=0;return; }
        stage.Finish();
        water.Finish();
        camera.Update();
        if(relightIn>0 && --relightIn==0) Run(()=>{layOut=true;Apply(true,true);});
        SyncAir();
        outlines.Update(gameGui.GameUiHidden);
        if(group.RemoveWhere(x=>!entities.TransformableEntities.Contains(x))>0) {
            InvalidateColors();Clear();status="A group member was removed. Review group members and recalculate.";
        }
        if(!ReferenceEquals(lastReferenceCamera,virtualCameras.CurrentCamera))
        {
            lastReferenceCamera=virtualCameras.CurrentCamera;cameraSettleFrames=3;
            palette=null;colorGeneration++;follow=false;autoFraming=null;
            status="Reference camera changed. Click Auto Light to recalculate for this view.";
            colorStatus="Camera changed. Auto Light will sample this camera's view.";
        }
        if(cameraSettleFrames>0) cameraSettleFrames--;
        if(colorTask is {IsCompleted:true})
        {
            var completed=colorTask; colorTask=null;
            var before=sampleBefore; sampleBefore=null;
            try {
                var result=completed.GetAwaiter().GetResult();
                if(pendingGeneration==colorGeneration && RearLights.NeedsSample(settings) && ReferenceEquals(pendingSubject,subject) && pendingManual==manual) {
                    palette=result;paletteSubject=subject;paletteManual=manual;
                    colorStatus=$"Sampled {result.CharacterSamples} character and {result.BackgroundSamples} background pixels. Palette locked until resampled.";
                    if(before!=null) Snapshot(before);
                    Apply(false,false);
                }
            } catch(Exception ex) {follow=false;colorStatus="Scene sampling failed: "+ex.Message;if(pendingGeneration==colorGeneration) { sampleBefore=before; UseFixedRear(); }}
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
        var viewProjection=camera->GetViewMatrix()*camera->GetProjectionMatrix();
        if(select || autoFraming==null) autoFraming=FrameFit.Choose(scenes[0],viewProjection);
        var used=settings.Framing==Framing.Auto ? settings with { Framing=autoFraming.Value } : settings;
        if(RearLights.NeedsSample(settings))
        {
            if(palette==null || !ReferenceEquals(paletteSubject,subject) || paletteManual!=manual)
            {
                // The lights come once the sample is in; the step to go back to is from before this change.
                if(snapshot) sampleBefore ??= beforeChange with {};
                BeginColorSample(scenes,viewProjection,inverse);return;
            }
            used=RearLights.WithScene(used,palette);
        }
        var rig=GroupLighting.Calculate(scenes,inverse.Translation,Vector3.TransformNormal(Vector3.UnitY,inverse),used);
        if(settings.AutoColor) rig=AutoColor.Apply(rig,palette!,settings.AutoColorStrength);
        if (snapshot) Snapshot();
        ApplyRig(rig,RigLayout.Of(used));
        lastRig=rig;
        status=$"{(manual ? "Manual target" : groupMode?$"Group ({scenes.Length} actors)":subject!.FriendlyName)}: {Lighting.StyleNames[(int)settings.Style]}. Adjust while viewing the actual shadows.";
    }
    // Without a sample there would be no lights at all, so Double rim falls back to its own two colors.
    private void UseFixedRear()
    {
        if(settings.AutoColor || !RearLights.FromScene(settings)) { sampleBefore=null; return; }
        settings.RearFromScene=false;
        var before=sampleBefore ?? beforeChange with {}; sampleBefore=null;
        Run(()=>{Snapshot(before);Apply(false,false);status="Could not read colors from the scene, so the rear lights use fixed colors. "+colorStatus;});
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
        if(!sampleMask.IsUsable || mainViewport==0) {colorStatus="No visible body segments. Check the sampling guides and framing.";UseFixedRear();return;}
        pendingGeneration=++colorGeneration;
        pendingSubject=subject;pendingManual=manual;
        colorStatus="Sampling character and background from the game frame…";
        colorTask=sampler.Sample(mainViewport,sampleMask,settings.ColorMode,colorLifetime.Token);
    }
    private void ApplyRig(Rig rig,RigLayout layout)
    {
        owned.RemoveAll(x=>!entities.TransformableEntities.Contains(x));
        ReadSwitches();
        // Recalculate and the settings that place the lights replace positions set by hand; Live follow and the rest do not.
        bool fresh=layOut || layout!=lastLayout;
        layOut=false; lastLayout=layout;
        bool beamsChanged=lastBeams!=(settings.Focus,settings.BeamWidth); lastBeams=(settings.Focus,settings.BeamWidth);
        while(owned.Count>rig.Lamps.Length) {
            var extra=owned[^1];owned.RemoveAt(owned.Count-1);given.Remove(extra);
            if(extra.GameLight.IsValid) lighting.Destroy(extra.GameLight);
        }
        for(int i=0;i<rig.Lamps.Length;i++)
        {
            var lamp=rig.Lamps[i];
            // Point lights, or beams with Focus on. A lamp the user switched to another type keeps that type, its cone
            // and its texture; every lamp faces the subject (+Z, as Brio draws a spot cone) so a spot lights the face.
            var beam=LampBeam.For(rig,lamp,settings); float range=lamp.Range; string? texture=null; var scale=Vector3.One;
            var look=new LampLook(LightColorEncoding.ToEngine(lamp.Color),lamp.Intensity);
            // A shadowed fill would draw a second nose shadow, so fill never casts one unless it is switched on by hand.
            var finish=new LampFinish(lamp.Falloff,1,110,lamp.CastsShadow || (settings.CharacterShadows && lamp.Role!="Fill"));
            LampPlace Place(float reach)=>new(lamp.Position,LampAim.Toward(lamp.Position,lamp.Aim ?? rig.Target,rig.Up),reach,lamp.ShadowNear,Math.Max(17,reach));
            var place=Place(range); var gives=new LampGiven(lamp.Role,look,place,finish,beam);
            if(i<owned.Count && owned[i].GameLight.IsValid && owned[i].GameLight.GameLight->RenderLight!=null) {
                var current=owned[i].GameLight.GameLight->RenderLight;
                texture=lighting.GetLightTexturePath(owned[i].GameLight.GameLight);
                // The cone sizes a texture's pattern, so a light with a texture keeps its own.
                if(texture!=null) beam=ReadBeam(current);
                (beam,var beamGiven)=LampBeam.Resolve(given.GetValueOrDefault(owned[i])?.Beam,ReadBeam(current),beam,beamsChanged);
                gives=gives with { Beam=beamGiven };
                // Keep a range that was raised to reach the whole texture.
                if(texture!=null && beam.Type==LampBeam.Spot) place=Place(Math.Max(range,current->Range));
                // Live follow runs this several times a second; whatever was set by hand has to survive it.
                var was=Given(owned[i],lamp.Role);
                (place,var placed)=LampPlace.Resolve(was?.Place,ReadPlace(owned[i]),place,fresh);
                gives=gives with { Place=placed };
                look=LampLook.Resolve(was?.Look,ReadLook(current),look);
                finish=LampFinish.Resolve(was?.Finish,ReadFinish(current),finish);
                if(was!=null) scale=owned[i].GameLight.GameLight->Transform.Scale;
            }
            var dto=new LightDTO { FriendlyName=$"Portrait Light / {lamp.Role}", LightType=(LightType)beam.Type,
                Transform=new Transform { Position=place.Position,Rotation=place.Rotation,Scale=scale },
                Color=look.Color,Intensity=look.Intensity,Range=place.Range,Falloff=finish.Power,LightAngle=beam.Angle,FalloffAngle=beam.Smoothing,
                CharacterShadowRange=finish.ShadowRange,ShadowPlaneNear=place.ShadowNear,ShadowPlaneFar=place.ShadowFar, IsVisible=!hidden,
                TexturePath=texture };
            if (i>=owned.Count) owned.Add(lighting.SpawnPortraitLight(dto));
            else lighting.LoadLightFromDTO(dto,owned[i]);
            owned[i].RawName=dto.FriendlyName;
            given[owned[i]]=gives;
            owned[i].GameLight.SetVisibility(!hidden && enabledRoles.GetValueOrDefault(lamp.Role,true));
            if(owned[i].GameLight.GameLight->RenderLight!=null) {
                var render=owned[i].GameLight.GameLight->RenderLight;
                render->FalloffType=finish.Falloff switch {LightFalloff.Cubic=>FalloffType.Cubic,LightFalloff.Linear=>FalloffType.Linear,_=>FalloffType.Quadratic};
                if(finish.CastsShadow) render->LightFlags|=LightFlags.CharaShadow;
                else render->LightFlags&=~LightFlags.CharaShadow;
                owned[i].GameLight.Update();
            }
        }
    }
    private LampGiven? Given(LightEntity lamp,string role) => given.TryGetValue(lamp,out var x) && x.Role==role ? x : null;
    private static LampLook ReadLook(LightRenderObject* render) => new(render->Color,render->Intensity);
    private static LampBeam ReadBeam(LightRenderObject* render) => new((uint)render->EmissionType,render->SpotLightAngleDegrees,render->AngularFalloffDegrees);
    private static LampPlace ReadPlace(LightEntity lamp)
    {
        var light=lamp.GameLight.GameLight;
        return new(light->Transform.Position,light->Transform.Rotation,light->RenderLight->Range,light->RenderLight->ShadowPlaneNear,light->RenderLight->ShadowPlaneFar);
    }
    private static LampFinish ReadFinish(LightRenderObject* render) => new(
        render->FalloffType switch {FalloffType.Cubic=>LightFalloff.Cubic,FalloffType.Linear=>LightFalloff.Linear,_=>LightFalloff.Quadratic},
        render->FalloffFactor,render->CharacterShadowRange,render->LightFlags.HasFlag(LightFlags.CharaShadow));
    // A light can also be switched on and off in Scene.
    private void ReadSwitches()
    {
        if(hidden) return;
        foreach(var x in owned)
            if(entities.TransformableEntities.Contains(x) && x.GameLight.IsValid) enabledRoles[RoleOf(x)]=x.GameLight.IsVisible;
    }
    private void Snapshot(Settings? before=null)
    {
        if(history.Count>=UndoSteps) history.RemoveAt(0);
        history.Add(new(SaveLights(),(before ?? beforeChange) with {}));
    }
    private LightState[] SaveLights()
    {
        return [.. owned.Where(x=>entities.TransformableEntities.Contains(x)).Select(x=>{
            var dto=lighting.SaveLightDTO(x.GameLight,Vector3.Zero);
            if(dto != null) {dto.IsVisible=x.GameLight.IsVisible;dto.FriendlyName=x.RawName;}
            var render=x.GameLight.IsValid?x.GameLight.GameLight->RenderLight:null;
            return dto!=null && render!=null?new LightState(dto,render->FalloffType,render->LightFlags,Given(x,RoleOf(x))):null;
        }).OfType<LightState>()];
    }
    private void Clear()
    {
        foreach(var x in owned.ToArray())
            if(entities.TransformableEntities.Contains(x) && x.GameLight.IsValid) lighting.Destroy(x.GameLight);
        owned.Clear(); given.Clear(); lastRig=null;
    }
    private void Undo()
    {
        follow=false;
        if(history.Count==0) return;
        var step=history[^1]; history.RemoveAt(history.Count-1); Clear();
        if(step.Settings.AutoColor!=settings.AutoColor || step.Settings.ColorMode!=settings.ColorMode) InvalidateColors();
        settings=step.Settings with {}; beforeChange=settings with {}; dragging=false;
        var old=step.Lights;
        for(int i=0;i<old.Length;i++) {
            var state=old[i];var entity=lighting.SpawnPortraitLight(state.Dto);owned.Add(entity);enabledRoles[RoleOf(entity)]=state.Dto.IsVisible;
            if(state.Given is { } was) given[entity]=was;
            if(entity.GameLight.GameLight->RenderLight!=null) {
                entity.GameLight.GameLight->RenderLight->FalloffType=state.Falloff;
                entity.GameLight.GameLight->RenderLight->LightFlags=state.Flags;
                entity.GameLight.Update();
            }
        }
        hidden=false;
        status=old.Length>0 ? "Went back one step: the lights and their settings. Live follow is paused." : "Went back one step.";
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
    // The diagram shows the colors and positions the lamps really have.
    public Rig? Rig => owned.Count==0 || lastRig==null ? null : lastRig.Lamps.Length!=Lamps.Length ? lastRig
        : lastRig with { Lamps=lastRig.Lamps.Select((lamp,i)=>lamp with { Color=Lamps[i].Color,
            Position=lampEntities[i].GameLight.IsValid ? lampEntities[i].GameLight.GameLight->Transform.Position : lamp.Position }).ToArray() };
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
        // Before the panel's controls run this frame, so a change can be taken back to it.
        beforeChange=settings with {};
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
            if(RearLights.NeedsSample(settings) && showSampleGuides) DrawSampleGuides();
        }
        catch(Exception ex) {status=ex.Message;follow=false;}
    }
    private LampRow ReadLamp(LightEntity x)
    {
        var render=x.GameLight.IsValid ? x.GameLight.GameLight->RenderLight : null;
        if(render==null) return new(RoleOf(x),"Not available",Vector3.Zero,false,false);
        var was=Given(x,RoleOf(x)); var place=ReadPlace(x);
        bool moved=was!=null && was.Place.Moved(place);
        bool edited=was!=null && !was.Matches(ReadLook(render),place,ReadFinish(render),ReadBeam(render));
        string type=render->EmissionType switch { LightType.SpotLight=>"Spot",LightType.FlatLight=>"Flat",LightType.PointLight=>"Point",_=>"Light" };
        return new(RoleOf(x),$"{type}, intensity {render->Intensity:0.00}{(moved?", moved":"")}",LightColorEncoding.ToDisplay(render->Color),x.GameLight.IsVisible,edited);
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
    // ---- Background ----
    public BackdropSettings Backdrop { get; } = new();
    public bool HasBackdrop => stage.Exists;
    public string BackdropStatus => stage.Stuck is > 0 and var stuck ? $"{stuck} of the models did not load. /xllog says which." : scenery.Catalog.Problem.Length>0 ? $"{backdropStatus} Some scenery was left out. {scenery.Catalog.Problem}".Trim() : backdropStatus;
    public BackdropSet[] BackdropSets => scenery.Catalog.Sets;
    public string[] BackdropNames => scenery.Catalog.Names;
    public void WatchScenery() => scenery.Watch();
    public void OpenSceneryFolder()
    {
        try { Directory.CreateDirectory(SceneryPacks.Folder); OpenLink(SceneryPacks.Folder); }
        catch(Exception ex) { backdropStatus="Could not open the scenery folder: "+ex.Message; Brio.Log.Warning(ex,"Could not open the scenery folder"); }
    }
    // The list changed while playing: stay on the same set, wherever it is now.
    private void SceneryChanged(SceneryCatalog before)
    {
        var now=scenery.Catalog;int index=Array.IndexOf(now.Names,before.Names[Math.Clamp(Backdrop.Set,0,before.Names.Length-1)]);
        if(index>=0) Backdrop.Set=index; else Backdrop.Choose(0,now.Sets);
        int added=now.Names.Except(before.Names).Count();
        backdropStatus=added>0 ? $"Found {added} new backgrounds. They are at the end of the list." : "The scenery list is up to date.";
    }
    public void PlaceBackdrop(bool matchLight) => RunBackdrop(()=>{
        ResolveSubject();
        if(!HasTarget) { backdropStatus="Choose a character first. The background goes behind them.";return; }
        var camera=cameras.GetCurrentCamera();
        if(camera==null || cameraSettleFrames>0 || !Matrix4x4.Invert(camera->GetViewMatrix(),out var inverse)) { backdropStatus="The camera is not ready. Try again in a moment.";return; }
        var projection=camera->GetProjectionMatrix();
        // With a group, the background goes behind whoever stands farthest back.
        var forward=Vector3.TransformNormal(new(0,0,projection.M34<0 ? -1 : 1),inverse);
        var feet=(manual ? [ReadManual()] : ActiveTargets().Select(ReadSubject).ToArray()).MaxBy(x=>Vector3.Dot(x.Body,forward))!.Body;
        stageView=new(feet,inverse.Translation,forward,1/Math.Max(.05f,Math.Abs(projection.M11)),1/Math.Max(.05f,Math.Abs(projection.M22)));
        ShowBackdrop();
        if(!matchLight) return;
        settings=Backdrops.Match(settings,Backdrop.Set,scenery.Catalog.Sets);
        InvalidateColors();layOut=true;Apply(true,true);
    });
    public void BackdropChanged() => RunBackdrop(()=>{ if(stage.Exists && stageView!=null) ShowBackdrop(); });
    public void RemoveBackdrop() => RunBackdrop(()=>{stage.Remove();stageView=null;backdropStatus="";});
    private Subject ReadManual() => new(manualTarget,Quaternion.Identity,manualTarget-Vector3.UnitY*manualSize*.5f,manualSize) { HasFace=false };
    private void ShowBackdrop()
    {
        var plan=Backdrops.Plan(stageView!.Value,Backdrop,scenery.Catalog.Sets);
        if(!scenery.Ready(plan)) throw new InvalidOperationException("this scenery needs Penumbra, with Penumbra integration switched on in Brio's settings.");
        stage.Show(plan);
        backdropStatus=$"{plan.Pieces.Length} pieces and {plan.Glows.Length} lights, in the Background folder in Scene.";
    }
    // A background that fails must not stop Live follow or hide what the lights report.
    private void RunBackdrop(Action action) => Run(()=>{
        if(!gpose.IsGPosing) return;
        try { action(); }
        catch(Exception ex) { backdropStatus="Could not place the background: "+ex.Message; Brio.Log.Error(ex,"Portrait Light background failed"); }
    });

    // ---- Water ----
    public PuddleSettings Puddle => water.Puddle;
    public bool HasPuddle => water.HasPuddle;
    public bool HasWater => water.Exists;
    public bool HasWaterEffect => water.HasEffect;
    public string WaterStatus => waterStatus;
    public int WaterEffect
    {
        get => waterEffect;
        set { int i=Math.Clamp(value,0,Water.Effects.Length-1); if(i!=waterEffect) { waterEffect=i; waterFreeze=Water.Effects[i].Freeze; } }
    }
    public float WaterFreeze { get => waterFreeze; set => waterFreeze=Water.ClampFreeze(value); }
    public void AddPuddle() => RunWater(()=>{ water.AddPuddle(Feet()); waterStatus=$"{Counted()}, in the Water folder in Scene."; });
    public void PuddleChanged() => RunWater(water.ReshapePuddle);
    public void AddWaterEffect() => RunWater(()=>{ water.AddEffect(Water.Effects[waterEffect],Feet(),waterFreeze); waterStatus=$"{Counted()}, in the Water folder in Scene."; });
    public void WaterFreezeChanged() => RunWater(()=>water.Freeze(waterFreeze));
    public void PlayWaterAgain() => RunWater(water.PlayAgain);
    public void RemoveWater() => RunWater(()=>{ water.Remove(); waterStatus=""; });
    private string Counted() => water.Count==1 ? "1 piece of water" : $"{water.Count} pieces of water";
    // At the feet of the chosen character, or under the manual target.
    private Vector3 Feet()
    {
        ResolveSubject();
        var target=ActiveTargets();
        if(!manual && target.Length==0) throw new InvalidOperationException("Choose a character first. The water goes at their feet.");
        return (manual ? ReadManual() : ReadSubject(target[0])).Body;
    }
    private void RunWater(Action action) => Run(()=>{
        if(!gpose.IsGPosing) return;
        try { action(); }
        catch(Exception ex) { waterStatus="Could not place the water: "+ex.Message; Brio.Log.Error(ex,"Portrait Light water failed"); }
    });

    // ---- Outlines and pictures ----
    public int OutlineOf(int character) => character>=0 && character<available.Length ? outlines.Get(available[character]) : 0;
    public string[] OutlineNames => CharacterOutlines.Names;
    public bool AnyOutline => outlines.Any;
    public void SetOutline(int character, int color)
    {
        if(character<0 || character>=available.Length) return;
        var actor=available[character];
        Run(()=>{if(entities.TransformableEntities.Contains(actor)) outlines.Set(actor,color);});
    }
    public void OutlineEveryone(int color)
    {
        var all=available;
        Run(()=>{foreach(var actor in all) if(entities.TransformableEntities.Contains(actor)) outlines.Set(actor,color);});
    }
    public void RemoveOutlines() => Run(()=>outlines.Clear(gameGui.GameUiHidden));

    public BorderSettings Border => pictures.Border;
    public bool ShowBorder { get => pictures.ShowBorder; set => pictures.ShowBorder=value; }
    public bool PictureBusy => pictures.Busy;
    public string PictureStatus => pictures.Status;
    public void SavePicture() => pictures.Save(mainViewport);
    public void OpenPictureFolder() => pictures.OpenFolder();
    public void AddBorderToFile() => UIManager.Instance.FileDialogManager.OpenFileDialog("Choose a picture for the border###border_picture_dialog",
        "Pictures{.png,.jpg,.jpeg,.bmp,.gif,.tif,.tiff,.webp}",(success,paths)=>{
            if(!success || paths.Count!=1) return;
            pictureFolder=Path.GetDirectoryName(paths[0]);
            pictures.AddTo(paths[0]);
        },1,pictureFolder,true);
    private string? pictureFolder;
    private void DrawBorder()
    {
        screen=ImGui.GetMainViewport().Size;
        pictures.DrawPreview(gpose.IsGPosing);
        camera.DrawGuide(gpose.IsGPosing);
    }

    // ---- Camera angles and matching a picture ----
    public CameraStudio Camera => camera;
    private float ScreenAspect => screen.X>1 && screen.Y>1 ? screen.X/screen.Y : 16/9f;
    // The usual angles fill the part of the screen the picture is cut to.
    private ScreenPart CutPart()
    {
        if(screen.X<2 || screen.Y<2) return ScreenPart.Whole;
        var (x,y,w,h)=PictureBorders.Crop((int)screen.X,(int)screen.Y,pictures.Border);
        return new(x/screen.X,y/screen.Y,w/screen.X,h/screen.Y);
    }
    private CameraBody? CameraBodyNow()
    {
        if(!gpose.IsGPosing) { camera.Status="Enter GPose first."; return null; }
        if(manual)
        {
            var feet=manualTarget-Vector3.UnitY*manualSize*.5f;
            return new(feet,Vector3.Lerp(feet,manualTarget,.35f),Vector3.Lerp(feet,manualTarget,.65f),manualTarget,CameraSideNow(feet,Vector3.UnitZ));
        }
        ResolveSubject();
        if(subject is not { } actor) { camera.Status="Choose a character under Subject first."; return null; }
        return ReadCameraBody(actor);
    }
    private CameraBody ReadCameraBody(ActorEntity actor)
    {
        if (!entities.TransformableEntities.Contains(actor)) throw new InvalidOperationException("Subject is no longer in this scene.");
        if (!actor.TryGetCapability<SkeletonPosingCapability>(out var skeleton)) throw new InvalidOperationException("No skeleton available.");
        var head=skeleton.GetBone("j_kao", PoseInfoSlot.Character);
        if (head == null || !head.Skeleton.IsValid) throw new InvalidOperationException("No head bone available.");
        var cb=head.Skeleton.CharacterBase;
        if (cb == null) throw new InvalidOperationException("Character model is unavailable.");
        head.Skeleton.UpdateCachedTransforms();
        Vector3 scale=(Vector3)cb->CharacterBase.DrawObject.Object.Scale * cb->ScaleFactor;
        Quaternion rotation=cb->CharacterBase.DrawObject.Object.Rotation;
        Vector3 root=cb->CharacterBase.DrawObject.Object.Position;
        var matrix=Matrix4x4.CreateScale(scale)*Matrix4x4.CreateFromQuaternion(rotation)*Matrix4x4.CreateTranslation(root);
        var top=Vector3.Transform(head.LastTransform.Position,matrix);
        Vector3? Bone(string name) { var b=skeleton.GetBone(name,PoseInfoSlot.Character); return b==null||!b.Skeleton.IsValid ? null : Vector3.Transform(b.LastTransform.Position,matrix); }
        Vector3 Pair(string name, Vector3 fallback) => (Bone(name+"_l"),Bone(name+"_r")) switch { (Vector3 l,Vector3 r) => (l+r)/2, (Vector3 l,null) => l, (null,Vector3 r) => r, _ => fallback };
        // The ground between the feet: under the ankles, at the toes, or where the character stands if that is close by.
        var ankles=Pair("j_asi_d",root);
        float toes=MathF.Min(Bone("j_asi_e_l")?.Y ?? ankles.Y, Bone("j_asi_e_r")?.Y ?? ankles.Y);
        float ground=MathF.Abs(toes-root.Y)<.25f*MathF.Max(.3f,scale.Y) ? root.Y : toes-.03f*scale.Y;
        var feet=new Vector3(ankles.X,ground,ankles.Z);
        var waist=Bone("j_kosi") ?? Vector3.Lerp(feet,top,.62f);
        var knees=Pair("j_asi_b",Vector3.Lerp(feet,top,.32f));
        return new(feet,knees,waist,top,Vector3.Transform(Vector3.UnitZ,rotation));
    }
    private Vector3 CameraSideNow(Vector3 from, Vector3 fallback)
    {
        var c=cameras.GetCurrentCamera();
        return c!=null && Matrix4x4.Invert(c->GetViewMatrix(),out var inverse) ? CameraShots.Level(inverse.Translation-from,fallback) : fallback;
    }
    // Once the lens has settled: checks that the game shows the head where it was planned, then lights again.
    private void CameraPlaced(Vector3 head, Vector2? planned, Style? light=null)
    {
        var c=cameras.GetCurrentCamera();
        if(planned is Vector2 want && c!=null && ColorSampleMask.Project(head,c->GetViewMatrix()*c->GetProjectionMatrix(),out var got))
        {
            float off=Vector2.Distance(got,want);
            Brio.Log.Info($"Portrait Light camera check: the head lands at {got.X:0.000}, {got.Y:0.000}; planned {want.X:0.000}, {want.Y:0.000}");
            if(off>.05f) camera.Status+=$" The camera did not land as planned: the head is {off*100:0}% of the screen from its place.";
        }
        if((camera.Relight || relightAlways) && HasTarget)
        {
            // Undo after the lights go back to the style and the lights from before.
            if(light is Style s) Lighting.UseStyle(settings,s);
            relightIn=4;
        }
        relightAlways=false;
    }
    // If the game cannot give the lens, atLens finds the camera for the lens it gives; the check uses where the camera ends.
    // If the game cannot give the lens, atLens finds the camera for the lens it gives; the check uses where the camera ends.
    // Light, if given, is the style to light again with.
    private void PlaceAt(CameraPose pose, CameraBody body, Func<float,CameraPose?> atLens, Style? light=null) =>
        camera.Place(pose,atLens,end=>Run(()=>CameraPlaced(body.Head,CameraShots.Project(end,body.Head,ScreenAspect),light)));
    public void PlaceCamera() => Run(()=>{
        var kind=CameraShots.Kinds[Math.Clamp(camera.Angle,0,CameraShots.Kinds.Length-1)];
        PlaceAngle(kind, camera.Relight && camera.LightToSuit ? ShotLighting.LightFor(kind.Angle).Light : null);
    });
    public void PlaceCameraFor(Style style) => Run(()=>{
        var kind=CameraShots.Kinds[CameraShots.IndexOf(ShotLighting.CameraFor(style).Angle)];
        camera.Angle=CameraShots.IndexOf(kind.Angle);
        // From the lights, the lights stay as chosen: only the view changes, so they are placed again for it.
        PlaceAngle(kind,null,always:true);
    });
    private void PlaceAngle(CameraAngleKind kind, Style? light, bool always=false)
    {
        if(CameraBodyNow() is not { } body) return;
        bool other=camera.OtherSide; var part=CutPart(); float aspect=ScreenAspect;
        PlaceAt(CameraShots.Shot(kind.Angle,body,aspect,other,part),body,fov=>CameraShots.Shot(kind.Angle,body,aspect,other,part,fov),light);
        relightAlways=always;
        camera.Status=$"{kind.Name}: the camera is in place"+(light is Style s && s!=settings.Style ? $", lit with {Lighting.StyleNames[(int)s]}" : "")+". Move it from here with Brio's free camera keys.";
    }
    private bool relightAlways;
    public void MatchCamera() => Run(()=>{
        if(camera.PictureAspect is not float picture) { camera.Status="Choose a picture first, and wait for it to show."; return; }
        if(camera.Marks.Count<1) { camera.Status="Mark at least one place on the character in the picture."; return; }
        if(CameraBodyNow() is not { } body) return;
        var side=camera.FromFront ? body.Facing : CameraSideNow(body.Feet,body.Facing);
        var marks=new PictureMarks { Body=new(camera.Marks), Horizon=camera.Horizon, HorizonTilt=camera.HorizonTilt };
        float aspect=ScreenAspect; var part=ScreenPart.Fit(picture,aspect); var lens=camera.Lens;
        var match=CameraShots.Match(marks,body,side,aspect,part,lens);
        PlaceAt(match.Pose,body,fov=>CameraShots.Match(marks,body,side,aspect,part,lens,fov).Pose);
        camera.Report(match,match.Pose.Position.Y-body.Feet.Y);
    });
    public void UndoCamera() => Run(camera.Undo);
    public void ChooseCameraPicture() => UIManager.Instance.FileDialogManager.OpenFileDialog("Choose a picture to match###camera_picture_dialog",
        "Pictures{.png,.jpg,.jpeg,.bmp,.gif,.tif,.tiff,.webp}",(success,paths)=>{
            if(!success || paths.Count!=1) return;
            pictureFolder=Path.GetDirectoryName(paths[0]);
            camera.UsePicture(paths[0]);
        },1,pictureFolder,true);
    // Saved pictures get the shape of the picture being matched, so they line up with it.
    public void CutToCameraPicture()
    {
        if(camera.PictureAspect is not float aspect) return;
        var (w,h)=CameraStudio.Sides(aspect);
        var b=pictures.Border;
        b.Shape=PictureShape.Custom; b.ShapeWidth=w; b.ShapeHeight=h; b.Position=0;
        camera.Status=$"Saved pictures are now cut to {w}:{h}, the picture's shape.";
    }

    // Stickers of the user's own pictures.
    public void AddStickerPicture() => UIManager.Instance.FileDialogManager.OpenFileDialog("Choose a picture for the sticker###sticker_picture_dialog",
        "Pictures{.png,.jpg,.jpeg,.bmp,.gif,.tif,.tiff,.webp}",(success,paths)=>{
            if(!success || paths.Count!=1) return;
            pictureFolder=Path.GetDirectoryName(paths[0]);
            var b=pictures.Border;
            if(b.Stickers.Length>=PictureOverlays.MaxStickers) return;
            pictures.ReloadSticker(paths[0]);
            b.Stickers=[..b.Stickers,new Sticker(StickerShape.Picture){File=paths[0],Size=.3f,X=.5f,Y=.5f}];
        },1,pictureFolder,true);

    // Stamping new screenshots: the game's own screenshot folder, and one more the user picks (for ReShade or GShade).
    private readonly IGameConfig gameConfig;
    private string? extraStampFolder;
    public bool StampScreenshots
    {
        get => pictures.Stamping;
        set => pictures.Stamp(value?StampTargets():null);
    }
    public bool StampOnlyPosing { get => pictures.StampOnlyPosing; set => pictures.StampOnlyPosing=value; }
    public IReadOnlyList<string> StampFolders => pictures.Stamping?pictures.StampFolders:StampTargets();
    public string? ExtraStampFolder => extraStampFolder;
    public int StampedCount => pictures.Stamped;
    public void ChooseStampFolder() => UIManager.Instance.FileDialogManager.OpenFolderDialog("Choose a screenshot folder to watch###stamp_folder_dialog",
        (success,path)=>{
            if(!success || string.IsNullOrWhiteSpace(path)) return;
            extraStampFolder=path;
            if(pictures.Stamping) pictures.Stamp(StampTargets());
        },extraStampFolder??pictureFolder,true);
    public void ForgetStampFolder()
    {
        extraStampFolder=null;
        if(pictures.Stamping) pictures.Stamp(StampTargets());
    }
    private string[] StampTargets()
    {
        var list=new List<string>();
        // The game keeps its folder in its own settings; empty means the usual one under Documents.
        string? game=null;
        try { if(gameConfig.TryGet(SystemConfigOption.ScreenShotDir,out string dir) && !string.IsNullOrWhiteSpace(dir)) game=dir; }
        catch(Exception ex) { Brio.Log.Warning(ex,"Portrait Light could not read the game's screenshot folder"); }
        list.Add(game ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),"My Games","FINAL FANTASY XIV - A Realm Reborn","screenshots"));
        if(extraStampFolder is not null) list.Add(extraStampFolder);
        return [..list.Distinct(StringComparer.OrdinalIgnoreCase)];
    }

    public void LoadRecipe() {var keep=settings;settings=Lighting.Recipe(settings.Style) with {Surroundings=keep.Surroundings,SurroundingsStrength=keep.SurroundingsStrength,Haze=keep.Haze,Breeze=keep.Breeze,Wet=keep.Wet};InvalidateColors();SettingsChanged(false);}
    void IPortraitLightModel.InvalidateColors() => InvalidateColors();
    public void SettingsChanged(bool drag)
    {
        bool snapshot=!(drag && dragging);
        dragging=drag;
        var before=beforeChange with {};
        // Without lights there is nothing to place again, but the step is still kept so Undo puts the setting back.
        if(owned.Count>0) Run(()=>{ if(snapshot) Snapshot(before); Apply(false,false); });
        else if(snapshot && before!=settings) Run(()=>Snapshot(before));
    }
    public void EndDrag() => dragging=false;

    public void AutoLight() => Run(()=>{layOut=true;Apply(true,true);});
    public void ToggleHidden() => Run(()=> {
        ReadSwitches();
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
        Run(()=>{Snapshot();given.Remove(lamp);Apply(false,false);});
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
            loaded.Validate(); var before=beforeChange; settings=loaded;InvalidateColors();status=$"Loaded preset {name}.";
            if(owned.Count>0) Apply(false,true); else Snapshot(before);
        });
    }
    public void ImportOlderPresets() => Run(ImportLegacyPresets);
    public void OpenLink(string url) => System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo { FileName=url,UseShellExecute=true });

    private static string RoleOf(LightEntity entity) => entity.RawName[(entity.RawName.LastIndexOf('/')+1)..].Trim();
    public void Dispose()
    {
        if(disposed) return;
        disposed=true;follow=false;colorLifetime.Cancel();colorLifetime.Dispose();framework.Update-=Update;scenery.Changed-=SceneryChanged;
        drawing.Draw-=DrawBorder;pictures.Dispose();
        if(gpose.IsGPosing) outlines.Clear(gameGui.GameUiHidden);
        LeaveAir();
        Clear();
    }

    // ---- Surroundings: haze, a breeze and a wet sheen to suit the style (StyleSurroundings) ----
    // Fog and wind go through Brio's environment overrides, as its Environment editor does; wetness is written to the
    // character the way Brio's appearance editor does, without a redraw. Everything is worked out from the zone's own
    // values, kept from before Portrait Light first changed them, so setting the same look again changes nothing and
    // turning it off puts the zone back. Undo puts the style back and the surroundings follow it.
    private readonly EnvironmentService environment;
    private sealed record ZoneAir(bool FogOn,EnvFog Fog,bool WindOn,EnvWind Wind);
    private ZoneAir? zoneAir;
    private readonly Dictionary<ActorEntity,(float Wet,float Depth)> zoneWet=[];
    private AirLook? airLook;
    private ActorEntity[] airWet=[];
    private string airStatus="";
    public string AirStatus => airStatus;
    private Framing AirFraming() => settings.Framing==Framing.Auto ? autoFraming ?? Framing.HalfBody : settings.Framing;
    private void SyncAir()
    {
        if(!settings.Surroundings && zoneAir==null && zoneWet.Count==0) { airLook=null; airWet=[]; airStatus=""; return; }
        var look=settings.Surroundings ? StyleSurroundings.Choose(settings.Style,AirFraming(),water.Exists,settings.SurroundingsStrength,settings.Haze,settings.Breeze,settings.Wet) : null;
        var wetTargets=look is { Wet: >0 } && !manual ? ActiveTargets().Where(x=>entities.TransformableEntities.Contains(x)).ToArray() : [];
        if(look==airLook && wetTargets.SequenceEqual(airWet)) return;
        var env=BrioEnvManager.Instance();
        if(env==null) return;
        airLook=look; airWet=wetTargets;
        if(look==null || look.Empty) {
            PutAirBack(env,true);
            airStatus=look==null ? "" : $"{Lighting.StyleNames[(int)settings.Style]}: {look.Why} Nothing to add with these switches.";
            return;
        }
        zoneAir ??= new(environment.EnvironmentOverrideState.HasFlag(EnvironmentOverrideState.Fog),env->EnvState.Fog,
            environment.EnvironmentOverrideState.HasFlag(EnvironmentOverrideState.Wind),env->EnvState.Wind);
        if(look.Haze>0) {
            var zone=zoneAir.Fog;
            var made=StyleSurroundings.Fog(new(zone.Color,zone.Distance,zone.Thickness,zone.FogOpacity),look.Haze,look.HazeColor);
            var fog=zone; fog.Color=made.Color; fog.Distance=made.Distance; fog.Thickness=made.Thickness; fog.FogOpacity=made.Opacity;
            env->EnvState.Fog=fog; environment.EnvironmentOverrideState|=EnvironmentOverrideState.Fog;
        } else PutFogBack(env);
        if(look.Breeze>0) {
            var wind=zoneAir.Wind; wind.Speed=StyleSurroundings.Wind(zoneAir.Wind.Speed,look.Breeze);
            env->EnvState.Wind=wind; environment.EnvironmentOverrideState|=EnvironmentOverrideState.Wind;
        } else PutWindBack(env);
        foreach(var actor in zoneWet.Keys.Except(wetTargets).ToArray()) PutWetBack(actor);
        foreach(var actor in wetTargets)
        {
            if(actor.GameObject is not ICharacter character) continue;
            var body=character.GetCharacterBase();
            if(body==null) continue;
            if(!zoneWet.TryGetValue(actor,out var was)) zoneWet[actor]=was=(body->Wetness,body->WetnessDepth);
            (body->Wetness,body->WetnessDepth)=StyleSurroundings.Wetness(was.Wet,was.Depth,look.Wet);
        }
        static string Share(float x) => $"{MathF.Round(x*100)}%";
        airStatus=$"{Lighting.StyleNames[(int)settings.Style]}: {look.Why} Now haze {Share(look.Haze)}, breeze {Share(look.Breeze/StyleSurroundings.BreezeSpeed)}, wet {Share(look.Wet)}"
            +(look.Wet>0 && manual ? " (not with a manual target)." : ".");
    }
    private void PutFogBack(BrioEnvManager* env)
    {
        if(zoneAir==null) return;
        if(zoneAir.FogOn) env->EnvState.Fog=zoneAir.Fog; else environment.EnvironmentOverrideState&=~EnvironmentOverrideState.Fog;
    }
    private void PutWindBack(BrioEnvManager* env)
    {
        if(zoneAir==null) return;
        if(zoneAir.WindOn) env->EnvState.Wind=zoneAir.Wind; else environment.EnvironmentOverrideState&=~EnvironmentOverrideState.Wind;
    }
    private void PutWetBack(ActorEntity actor)
    {
        if(!zoneWet.Remove(actor,out var was) || !entities.TransformableEntities.Contains(actor) || actor.GameObject is not ICharacter character) return;
        var body=character.GetCharacterBase();
        if(body!=null) (body->Wetness,body->WetnessDepth)=was;
    }
    private void PutAirBack(BrioEnvManager* env,bool wet)
    {
        PutFogBack(env); PutWindBack(env); zoneAir=null;
        if(wet) foreach(var actor in zoneWet.Keys.ToArray()) PutWetBack(actor);
        zoneWet.Clear();
    }
    // Leaving GPose or unloading: the fog and wind go back. The characters may be gone, so their wetness is left to the game.
    private void LeaveAir()
    {
        if(zoneAir==null && zoneWet.Count==0) return;
        var env=BrioEnvManager.Instance();
        if(env!=null) PutAirBack(env,false);
        zoneAir=null; zoneWet.Clear(); airLook=null; airWet=[]; airStatus="";
    }
}
