// SPDX-License-Identifier: GPL-3.0-only
// Portrait Light modifications, 2026; release notices updated 2026-12-13.
using System.Numerics;
using System.Text.Json;
using PortraitLight.Core;

int checks=0;
void Check(bool ok,string name) { if(!ok) throw new Exception(name); checks++; }
void Near(Vector3 a,Vector3 b,string name) => Check(Vector3.Distance(a,b)<.0005f,name);
var subject=new Subject(new(0,1.6f,0),Quaternion.Identity,Vector3.Zero,1.8f);
var camera=new Vector3(0,1.6f,4);
foreach(var style in Enum.GetValues<Style>())
foreach(var alignment in Enum.GetValues<Alignment>())
foreach(var framing in Enum.GetValues<Framing>())
foreach(float size in new[]{.45f,1.8f,4f})
{
    var s=new Settings{Style=style,Alignment=alignment,Framing=framing};
    var rig=Lighting.Calculate(subject with {Size=size},camera,Vector3.UnitY,s);
    Check(rig.Lamps.Length==(style==Style.DoubleRim?4:3)||style==Style.Rim&&rig.Lamps.Length==2,"lamp budget");
    foreach(var l in rig.Lamps) Check(float.IsFinite(l.Position.Length()+l.Intensity+l.Range)&&l.Range>0,"finite lamp");
    var shift=new Vector3(32,-18,5);
    var moved=Lighting.Calculate(subject with {Head=subject.Head+shift,Body=subject.Body+shift,Size=size},camera+shift,Vector3.UnitY,s);
    for(int i=0;i<rig.Lamps.Length;i++) Near(rig.Lamps[i].Position+shift,moved.Lamps[i].Position,"translation equivariance");
}
foreach(var angle in new[]{0f,.4f,1.57f,2.3f})
{
    var q=Quaternion.CreateFromAxisAngle(Vector3.UnitZ,angle);
    var s=new Settings{Style=Style.Rembrandt};
    var original=Lighting.Calculate(subject,camera,Vector3.UnitY,s);
    var rotated=Lighting.Calculate(subject with {Head=Vector3.Transform(subject.Head,q),Rotation=q},Vector3.Transform(camera,q),Vector3.Transform(Vector3.UnitY,q),s);
    for(int i=0;i<original.Lamps.Length;i++) Near(Vector3.Transform(original.Lamps[i].Position,q),rotated.Lamps[i].Position,"tilted / lying rig rotates with scene");
}
// Backgrounds of furniture behind the character.
{
    Vector3 feet=new(12,3,-7);
    var tileWidth=new Dictionary<string,float>{["Curtain"]=3.9f,["Hedge"]=4.6f,["Flower wall"]=4.1f,["Stone wall"]=4.06f,["Studio screen"]=4,["Ivy wall"]=4.7f,["Bookshelf"]=4,["Log wall"]=4,["Wooden wall"]=4,["Hingan wall"]=4,["Marble wall"]=4,["Riviera wall"]=4,["Oasis wall"]=4,["Ice wall"]=4,["Oriental screen"]=4.6f,["Lattice planters"]=3.08f,["Bookshelf wall"]=4.2f,["Factory wall"]=4,["Dark wall"]=4,["Back wall"]=4,["Window wall"]=6,["Round window wall"]=6,["Allagan wall"]=4,["Colony wall"]=4,["Machine wall"]=4,["Highland wall"]=4,["White wall"]=4,["Arches"]=4.2f,["Sandstone wall"]=4};
    var turned=new HashSet<string>{"Weeping cherry tree","Cherry tree","Petals","Wisteria","Lupins","Maple tree","Ginkgo tree","Maple leaves","Bamboo","Snow","Snowman","Haunted pumpkins","Serving barrel","Beach chair","Dinosaur skeleton","Dinosaur skull","Vending machine"};
    foreach(float yaw in new[]{0f,.8f,2.6f,-1.9f}) foreach(float back in new[]{1.2f,3f,7f}) foreach(float high in new[]{.4f,1.4f,2.8f}) foreach(float beside in new[]{0f,.35f,-.35f})
    for(int set=0;set<Backdrops.Sets.Length;set++) foreach(float distance in new[]{1.5f,3.5f,8f}) foreach(float size in new[]{1f,1.6f}) foreach(bool tall in new[]{false,true})
    {
        float wide=tall?.4f:.7f,up=tall?.7f:.4f;
        var spin=Quaternion.CreateFromAxisAngle(Vector3.UnitY,yaw); Vector3 away=Vector3.Transform(-Vector3.UnitZ,spin),right=Vector3.Transform(Vector3.UnitX,spin);
        var eye=feet-away*back+right*beside*back+Vector3.UnitY*high; var look=Vector3.Normalize(away+Vector3.UnitY*(1.2f-high)*.3f);
        var s=new BackdropSettings{Distance=distance,Size=size}; s.Choose(set); var view=new BackdropView(feet,eye,look,wide,up); var plan=Backdrops.Plan(view,s);
        Check(plan.Pieces.Length is >0 and <=40 && plan.Glows.Length is >0 and <=4,"background size");
        Check(plan.Pieces.All(p=>float.IsFinite(p.Position.Length()+p.Scale.Length()) && p.Scale.X>0 && p.Scale.X<16 && MathF.Abs(p.Rotation.Length()-1)<1e-3f && p.Path.EndsWith(".sgb")),"finite background");
        Check(plan.Pieces.Where(p=>!turned.Contains(p.Name)).All(p=>Vector3.Dot(Vector3.Transform(Vector3.UnitZ,p.Rotation),-away)>.98f),"the background faces the camera");
        Check(plan.Pieces.All(p=>Vector3.Dot(Vector3.Transform(Vector3.UnitY,p.Rotation),Vector3.UnitY)>.98f),"the background stands upright");
        Check(plan.Pieces.Where(p=>p.Name!="Studio screen").All(p=>Vector3.Dot(p.Position-feet,away)>.45f),"nothing stands on or before the character");
        Check(plan.Glows.All(g=>Vector3.Dot(g.Position-feet,away)>.15f),"glows stay behind the character");
        // A set may stand a solid wall behind one that can be seen through; each layer is checked on its own.
        foreach(var wall in plan.Pieces.Where(p=>tileWidth.ContainsKey(p.Name)).GroupBy(p=>p.Name).Select(g=>g.ToArray())) {
            float Across(Vector3 p)=>Vector3.Dot(p-eye,right); float depth=Vector3.Dot(feet+away*distance-eye,away);
            float left=wall.Min(p=>Across(p.Position)-tileWidth[p.Name]*p.Scale.X/2),end=wall.Max(p=>Across(p.Position)+tileWidth[p.Name]*p.Scale.X/2);
            Check(left<=-depth*wide && end>=depth*wide,"the wall fills the picture");
            var sorted=wall.OrderBy(p=>Across(p.Position)).ToArray();
            for(int i=1;i<sorted.Length;i++) Check(Across(sorted[i].Position)-Across(sorted[i-1].Position)<=tileWidth[sorted[i].Name]*sorted[i].Scale.X+1e-3f,"no gaps in the wall");
            Check(sorted.Length%2==1,"no seam behind the character");
            Check(wall.All(p=>(p.Color!=null)==(Backdrops.Sets[set].Wall!=null)),"only a wall that can be dyed gets a color");
        }
        var shift=new Vector3(30,-8,4); var moved=Backdrops.Plan(view with {Feet=feet+shift,Camera=eye+shift},s);
        Check(moved.Pieces.Length==plan.Pieces.Length && moved.Pieces.Zip(plan.Pieces).All(z=>Vector3.Distance(z.First.Position-shift,z.Second.Position)<.002f),"the background moves with the scene");
    }
    var down=Backdrops.Plan(new(feet,feet+new Vector3(.2f,4,.1f),-Vector3.UnitY,.7f,.4f),new()); Check(down.Pieces.All(p=>float.IsFinite(p.Position.Length())),"looking straight down still works");
    bool refused=false; try { Backdrops.Plan(new(feet,new(float.NaN,0,0),Vector3.UnitZ,.7f,.4f),new()); } catch(ArgumentException) { refused=true; } Check(refused,"a camera that is not ready is refused");
    var pick=new BackdropSettings(); pick.Choose(99); Check(pick.Set==Backdrops.Sets.Length-1 && pick.Color==(Backdrops.Sets[^1].Wall??0xFFFFFF),"a set brings its wall color"); pick.Choose(4); Check(pick.Color==Backdrops.Sets[4].Wall,"a set brings its wall color");
    Check(Backdrops.Sets.Select(x=>x.Name).Distinct().Count()==Backdrops.Sets.Length && Enumerable.Range(0,Backdrops.Sets.Length).Select(i=>string.Join("|",Backdrops.Plan(new(feet,feet+new Vector3(0,1.4f,3),-Vector3.UnitZ,.7f,.4f),new(){Set=i}).Pieces.Select(p=>p.Path+p.Position))).Distinct().Count()==Backdrops.Sets.Length,"every set is its own");
    { // The Frontier sets, one for each kind of place
        var frontier=Backdrops.Sets.Where(x=>x.Name.StartsWith("Frontier ")).ToArray();
        Check(frontier.Length==14 && Backdrops.Sets[^14..].All(x=>x.Name.StartsWith("Frontier ")),"the fourteen Frontier sets come last");
        Check(frontier.All(x=>x.Wall==null && x.Glows!=null && x.Left!=x.Right && x.Items!.Any(i=>i.Do=="wall") && x.Items!.Length is >=3 and <=SceneryPack.MaximumItems && x.Items!.All(i=>i.Use.All(u=>u.StartsWith("bgcommon/hou/")))),"each is game furniture with a wall, a glow and two colors");
        Check(frontier.Select(x=>x.Left).Distinct().Count()>=12 && frontier.All(x=>x.Description.Length is >20 and <120),"their colors differ and each is described");
    }
    var match=Backdrops.Match(new Settings{Brightness=1.7f,AutoColor=true},4); match.Validate();
    Check(match.Style==Style.DoubleRim && match.Focus && !match.AutoColor && !RearLights.NeedsSample(match) && match.RearLeft==0xFF4FA8 && match.Brightness==1.7f,"matching the lights keeps the other settings");

    // Scenery from a folder on this computer.
    const string recipe="""
    { "name":"Test", "sets":[ { "name":"All", "about":"One of each.", "left":"#FF4FA8", "right":"#33d6ff", "glow":{"front":1,"up":2,"count":3,"strength":0.5}, "items":[
      { "do":"picture","use":["m_sky"],"name":"Sky","step":4,"height":3,"bottom":-1.5,"behind":1.6,"aside":-0.1 },
      { "do":"wall","use":["m_a","m_b"],"name":"Wall","step":4,"height":4 },
      { "do":"floor","use":["m_a"],"name":"Floor","step":4,"top":0.15,"behind":0.2 },
      { "do":"plants","use":["m_b"],"name":"Tree","step":5,"behind":2 },
      { "do":"pair","use":["m_a"],"name":"Lamp","aside":0.5,"front":0.8,"turn":20 },
      { "do":"one","use":["bgcommon/hou/outdoor/general/0165/asset/gar_b0_m0165.sgb"],"name":"Lantern","aside":-0.4,"front":0.5 },
      { "do":"bulbs","front":0.4 } ] } ] }
    """;
    var have=new HashSet<string>{"m_sky.mdl","m_a.mdl","m_b.mdl","scenery.json"};
    var pack=SceneryPack.Read("test_1",recipe,have); BackdropSet[] all=[..Backdrops.Sets,..pack.Sets];
    Check(pack.Sets.Length==1 && pack.Sets[0].Left==0xFF4FA8 && pack.Sets[0].Right==0x33D6FF && pack.Sets[0].Items!.Length==7,"a recipe is read");
    foreach(float yaw in new[]{0f,2.6f}) foreach(float back in new[]{1.2f,3f,7f}) foreach(float distance in new[]{1.5f,3.5f,8f}) foreach(float size in new[]{.5f,1f,2f}) foreach(bool tall in new[]{false,true}) foreach(float beside in new[]{0f,.35f})
    {
        float wide=tall?.4f:.7f,up=tall?.7f:.4f; var spin=Quaternion.CreateFromAxisAngle(Vector3.UnitY,yaw); Vector3 away=Vector3.Transform(-Vector3.UnitZ,spin),right=Vector3.Transform(Vector3.UnitX,spin);
        var eye=feet-away*back+right*beside*back+Vector3.UnitY*1.4f; var s=new BackdropSettings{Distance=distance,Size=size}; s.Choose(all.Length-1,all); var plan=Backdrops.Plan(new(feet,eye,away,wide,up),s,all);
        Check(plan.Pieces.Length<=90 && plan.Glows.Length==3 && plan.Pieces.All(p=>float.IsFinite(p.Position.Length()+p.Scale.Length()) && p.Color==null && (SceneryPack.IsPackPath(p.Path)?SceneryPack.IsModel(p.Path):p.Path.EndsWith(".sgb"))),"a pack is laid out");
        Check(plan.Pieces.Where(p=>p.Name!="Floor").All(p=>Vector3.Dot(p.Position-feet,away)>.4f),"scenery stays behind the character");
        Check(plan.Pieces.Where(p=>p.Name=="Floor").All(p=>MathF.Abs(p.Position.Y+.15f*p.Scale.Y-feet.Y-.012f)<1e-3f),"the floor is level with the feet");
        var floor=plan.Pieces.Where(p=>p.Name=="Floor").ToArray(); Check(floor.Min(p=>Vector3.Dot(p.Position-eye,away)-2*p.Scale.Z)<=0 && floor.Max(p=>Vector3.Dot(p.Position-feet,away)+2*p.Scale.Z)>=distance,"the floor reaches from the camera to the wall");
        float depth=Vector3.Dot(feet+away*distance-eye,away); foreach(var (name,at) in new[]{("Wall",depth),("Sky",depth+1.6f)}) { var w=plan.Pieces.Where(p=>p.Name==name).ToArray(); if(size>=1) Check(w.Min(p=>Vector3.Dot(p.Position-eye,right)-2*p.Scale.X)<=-at*wide+.01f && w.Max(p=>Vector3.Dot(p.Position-eye,right)+2*p.Scale.X)>=at*wide-.01f,"scenery fills the picture"); }
    }
    Check(Backdrops.Match(new Settings(),all.Length-1,all).RearRight==0x33D6FF,"the lights match a pack");
    Check(SceneryPack.GamePath("test_1","m_a.mdl")=="bgcommon/portraitlight/scenery/test_1/m_a.mdl" && SceneryPack.GamePath("test_1","../a.mdl")==null && SceneryPack.GamePath("te/st","a.mdl")==null && SceneryPack.GamePath("test_1","a.exe")==null && SceneryPack.GamePath("test_1","A.mdl")==null,"only plain file names get a game path");
    foreach(var (id,bad) in new[]{("Test",recipe),("a/b",recipe),("",recipe),("t",""),("t","{}"),("t","[]"),("t","{\"name\":1}"),("t",recipe.Replace("m_sky","m_none")),("t",recipe.Replace("\"wall\"","\"run\"")),("t",recipe.Replace("m_sky","../m_sky")),("t",recipe.Replace("0165.sgb","0165.exe")),("t",recipe.Replace("#33d6ff","blue")),("t",recipe.Replace("\"height\":4","\"height\":0")),("t",recipe.Replace("\"height\":4","\"height\":1e99")),("t",recipe.Replace("\"step\":5","\"step\":\"5\"")),("t",recipe.Replace("\"One of each.\"","null"))})
    { bool no=false; try { SceneryPack.Read(id,bad,have); } catch(FormatException) { no=true; } Check(no,"a broken recipe is refused with a reason"); }

    { // Pieces joined along their own width, and pairs of models that face to the side (rc33).
        const string joined="""
        { "name":"Joined", "sets":[ { "name":"Rex", "about":"A head and a trunk.", "left":"#FFFFFF", "right":"#FFFFFF", "items":[
          { "do":"pair","use":["m_a"],"name":"Head","aside":2,"most":1.5,"front":0.4,"scale":0.8,"turn":160,"sideways":true },
          { "do":"pair","use":["m_b"],"name":"Body","aside":2,"most":1.5,"front":0.4,"scale":0.8,"turn":160,"sideways":true,"along":2.5 },
          { "do":"pair","use":["m_a"],"name":"Lamp","aside":0.5,"front":0.6,"turn":30,"along":1 },
          { "do":"one","use":["m_a"],"name":"One","aside":-0.3,"front":0.5,"turn":40 },
          { "do":"one","use":["m_b"],"name":"Next","aside":-0.3,"front":0.5,"turn":40,"along":-1.2 } ] } ] }
        """;
        var jp=SceneryPack.Read("test_2",joined,have); var flat=SceneryPack.Read("test_2",joined.Replace(",\"along\":1 }"," }"),have);
        Check(jp.Sets[0].Items![1].Along==2.5f && jp.Sets[0].Items![1].Sideways && !jp.Sets[0].Items![2].Sideways && jp.Sets[0].Items![0].Along==0 && flat.Sets[0].Items![2].Along==0,"along and sideways are read");
        static bool Close(Vector3 a,Vector3 b) => Vector3.Distance(a,b)<1e-3f;
        static Vector3 Width(BackdropPiece p) => Vector3.Transform(Vector3.UnitX,p.Rotation);
        foreach(float size in new[]{.5f,1f,2f}) foreach(float distance in new[]{1.5f,3.5f,8f}) foreach(float back in new[]{2f,4f})
        {
            var s=new BackdropSettings{Distance=distance,Size=size}; var view=new BackdropView(feet,feet+new Vector3(0,1.4f,back),-Vector3.UnitZ,.7f,.4f);
            BackdropPiece[] P(BackdropSet[] sets,string n) { s.Choose(sets.Length-1,sets); return [.. Backdrops.Plan(view,s,sets).Pieces.Where(p=>p.Name==n)]; }
            BackdropSet[] js=[..Backdrops.Sets,..jp.Sets],fs=[..Backdrops.Sets,..flat.Sets];
            var head=P(js,"Head"); var trunk=P(js,"Body"); var lamp=P(js,"Lamp"); var lamp0=P(fs,"Lamp"); var one=P(js,"One")[0]; var next=P(js,"Next")[0];
            foreach(var two in new[]{head,trunk,lamp}) Check(two.Length==2 && MathF.Abs(two[0].Position.X+two[1].Position.X-2*feet.X)<1e-3f && MathF.Abs(two[0].Position.Z-two[1].Position.Z)<1e-3f,"a pair stands mirrored across the middle");
            var w0=Width(head[0]); var w1=Width(head[1]); Check(Close(w1,new(-w0.X,w0.Y,w0.Z)) && w0.X<-.9f,"the second of a sideways pair faces the mirrored way");
            for(int k=0;k<2;k++) Check(Close(trunk[k].Position-head[k].Position,2.5f*.8f*size*Width(head[k])) && Close(Width(trunk[k]),Width(head[k])),"a trunk is joined to its head at every size and distance");
            Check(MathF.Abs(trunk[0].Position.X-feet.X)>MathF.Abs(head[0].Position.X-feet.X),"the heads face each other, the bodies are on the outside");
            Check(Close(lamp[0].Position-lamp0[0].Position,size*Width(lamp0[0])) && Close(lamp[1].Position-lamp0[1].Position,-size*Width(lamp0[1])),"along moves a pair the mirrored way");
            Check(Close(next.Position-one.Position,-1.2f*size*Width(one)),"along moves a single piece along its own width");
            var dig=new BackdropSettings{Distance=distance,Size=size}; dig.Choose(Array.FindIndex(Backdrops.Sets,x=>x.Name=="Dinosaur dig"));
            var rex=Backdrops.Plan(view,dig).Pieces; var skull=rex.Single(p=>p.Name=="Dinosaur skull"); var bones=rex.Single(p=>p.Name=="Dinosaur skeleton");
            Check(Close(bones.Position-skull.Position,2.6f*.9f*size*Width(skull)) && skull.Position.X<feet.X && bones.Position.X>skull.Position.X,"the Dinosaur dig's skull and skeleton make one T-rex");
        }
        foreach(var bad in new[]{joined.Replace("\"sideways\":true","\"sideways\":\"yes\""),joined.Replace("\"sideways\":true","\"sideways\":1"),joined.Replace("\"along\":2.5","\"along\":11")})
        { bool no=false; try { SceneryPack.Read("test_2",bad,have); } catch(FormatException) { no=true; } Check(no,"a wrong along or sideways is refused"); }
    }

    // Packs dropped into the scenery folder.
    var drop=Path.Combine(Path.GetTempPath(),"portraitlight-checks-"+Guid.NewGuid().ToString("N"));
    void Pack(string place,string text) { var to=Directory.CreateDirectory(Path.Combine(drop,place)).FullName; foreach(var n in have) File.WriteAllText(Path.Combine(to,n),n=="scenery.json"?text:"x"); }
    try
    {
        Check(SceneryFolder.Scan(drop)==SceneryCatalog.BuiltIn && SceneryFolder.Signature(drop)=="","no folder means only the built-in sets");
        Directory.CreateDirectory(drop); Check(SceneryFolder.Scan(drop).Sets.Length==Backdrops.Sets.Length && SceneryFolder.Signature(drop)=="","an empty folder too");
        Pack("one",recipe); var first=SceneryFolder.Signature(drop); var found=SceneryFolder.Scan(drop);
        Check(first!="" && first==SceneryFolder.Signature(drop) && found.Problem=="" && !found.Busy && found.Names[^1]=="Test: All" && found.Sets.Length==Backdrops.Sets.Length+1,"a dropped pack is found");
        Check(found.Files.Count==3 && found.Files["bgcommon/portraitlight/scenery/one/m_a.mdl"]==Path.Combine(drop,"one","m_a.mdl"),"its files are mapped");
        File.WriteAllText(Path.Combine(drop,"one","m_a.mdl"),"longer"); Check(SceneryFolder.Signature(drop)!=first,"a changed file is noticed");
        Pack("Copy of it/My Pack (2)",recipe.Replace("\"name\":\"Test\"","\"id\":\"two\", \"name\":\"Second\"")); found=SceneryFolder.Scan(drop);
        Check(found.Problem=="" && found.Names[^1]=="Second: All" | found.Names[^2]=="Second: All" && found.Files.ContainsKey("bgcommon/portraitlight/scenery/two/m_b.mdl"),"a pack inside another folder works, whatever the folder is called");
        Pack("Again",recipe.Replace("\"name\":\"Test\"","\"id\":\"two\", \"name\":\"Third\"")); Pack("broken","{"); File.WriteAllText(Path.Combine(drop,"pack.zip"),"x"); found=SceneryFolder.Scan(drop);
        Check(found.Sets.Length==Backdrops.Sets.Length+2 && found.Problem.Contains("already there") && found.Problem.Contains("broken:") && found.Problem.Contains("pack.zip: unzip it first"),"bad packs are left out with a reason, good ones stay");
        using(new FileStream(Path.Combine(drop,"one","scenery.json"),FileMode.Open,FileAccess.ReadWrite,FileShare.None)) Check(SceneryFolder.Scan(drop).Busy,"a file that is still being copied is tried again");
        Directory.Delete(Path.Combine(drop,"one"),true); Check(!SceneryFolder.Scan(drop).Names.Contains("Test: All"),"a removed pack leaves the list");
    }
    finally { if(Directory.Exists(drop)) Directory.Delete(drop,true); }

    // The face takes on what the two rear colors share.
    var gold=RearLights.Face(new(){RearLeft=0xFFB347,RearRight=0xFFB347}); var cross=RearLights.Face(new(){RearLeft=0xFF8A2E,RearRight=0x3D8CFF}); var none=RearLights.Face(new(){RearLeft=0xFFB347,RearRight=0xFFB347,FaceColor=0});
    Check(gold.Color.X>.99f && gold.Color.Y is >.7f and <.85f && gold.Color.Z is >.4f and <.6f && gold.Lift is >1 and <=1.5f,"gold rear lights warm the face");
    Check(MathF.Min(cross.Color.X,MathF.Min(cross.Color.Y,cross.Color.Z))>.85f,"orange and blue leave the face near neutral"); Near(none.Color,Vector3.One,"no color on the face"); Check(MathF.Abs(none.Lift-1)<1e-3f,"no lift without a color");
    Check(RearLights.Face(new(){RearLeft=0,RearRight=0}).Color==Vector3.One,"black rear lights leave the face alone");

    // Auto framing goes by what the picture shows.
    var body=new Subject(new(0,1.6f,0),Quaternion.Identity,Vector3.Zero,1.75f);
    Framing Shown(float y,float z)=>FrameFit.Choose(body,Matrix4x4.CreateLookAt(new(0,y,z),new(0,y,0),Vector3.UnitY)*Matrix4x4.CreatePerspectiveFieldOfView(.7f,1.78f,.1f,100));
    Check(Shown(1.6f,.8f)==Framing.Portrait && Shown(1.3f,2f)==Framing.HalfBody && Shown(.9f,4f)==Framing.FullBody && Shown(9,1)==Framing.Portrait,"framing follows the picture");
    Check((int)Framing.Auto==3 && new Settings().Framing==Framing.Auto && JsonSerializer.Deserialize<Settings>("{\"Framing\":0}")!.Framing==Framing.Portrait,"older presets keep their framing");
}
// Head bone data from Brio's T-pose: the bone's own axes are not forward/up, which once put the key
// below the face and the fill behind it.
var headBone=new Quaternion(0.70702f,-0.00001f,0.7072f,0.00015f);
var boneHead=new Vector3(0.00011f,1.61397f,0.04387f);var boneEyes=new Vector3(0.00011f,1.64797f,0.08186f);
var boneLeftEye=new Vector3(0.02641f,1.64797f,0.08187f);
foreach(var turn in new[]{0f,.7f,1.57f,3.1f,-2f})
foreach(var tilt in new[]{0f,.35f,-.35f})
{
    var pose=Quaternion.CreateFromAxisAngle(Vector3.UnitY,turn)*Quaternion.CreateFromAxisAngle(Vector3.UnitX,tilt);
    var rotation=HeadAxes.ToRig(pose*headBone);
    var faceFront=Vector3.Transform(Vector3.UnitZ,pose);var faceUp=Vector3.Transform(Vector3.UnitY,pose);var faceLeft=Vector3.Transform(Vector3.UnitX,pose);
    Check(Vector3.Distance(Vector3.Transform(Vector3.UnitZ,rotation),faceFront)<.01f,"head forward leaves the face");
    Check(Vector3.Distance(Vector3.Transform(Vector3.UnitY,rotation),faceUp)<.01f,"head up points to the crown");
    Check(Vector3.Dot(Vector3.Transform(boneEyes-boneHead,pose),Vector3.Transform(Vector3.UnitZ,rotation))>0,"eyes are in front of the head bone");
    Check(Vector3.Dot(Vector3.Transform(boneLeftEye-boneEyes,pose),Vector3.Transform(Vector3.UnitX,rotation))>0,"left eye is on the rig's positive side");
    var actor=new Subject(new(2,1.6f,-3),rotation,new(2,0,-3),1.8f);
    // Looking straight into the camera, both moving placements must agree.
    foreach(var alignment in new[]{Alignment.Camera,Alignment.Subject})
    foreach(var style in Enum.GetValues<Style>())
    {
        var rig=Lighting.Calculate(actor,actor.Head+faceFront*4,faceUp,new Settings{Style=style,Alignment=alignment,Elevation=Lighting.DefaultElevation(style)});
        Vector3 Offset(string role)=>Vector3.Normalize(rig.Lamps.Single(l=>l.Role==role).Position-rig.Target);
        var fill=Offset("Fill");
        if(style is Style.NeonCyberpunk or Style.BlackAndAmber or Style.DoubleRim or Style.Badger or Style.HairLight) continue; // Checked on its own. Authored recipes use a side counterlight.
        Check(Vector3.Dot(fill,faceFront)>.6f,"fill is in front of the face");
        Check(Vector3.Dot(Offset("Rim"),faceFront)<-.5f&&Vector3.Dot(Offset("Rim"),faceUp)>.2f,"rim is behind and above");
        if(style==Style.Rim) continue;
        var key=Offset("Key");
        Check(Vector3.Dot(key,faceUp)>(style is Style.Split or Style.SplitWithFill?.1f:.35f),"key is above the face");
        if(style is not (Style.Butterfly or Style.Clamshell)) Check(Vector3.Dot(key,faceLeft)*Vector3.Dot(fill,faceLeft)<0,"fill is across from the key");
        if(style is Style.ThreePoint or Style.Rembrandt or Style.LowKey) Check(Vector3.Dot(key,faceLeft)*Vector3.Dot(Offset("Rim"),faceLeft)>0,"key-side rim is diagonal to the fill");
    }
}
// Face patterns: the key must hold its angle to the face whatever the camera, framing or head direction.
var patterns=new Dictionary<Style,(float Azimuth,float Elevation)>{[Style.Rembrandt]=(50,35),[Style.Loop]=(30,25),[Style.Butterfly]=(0,35),[Style.Clamshell]=(0,35),[Style.Split]=(90,10),[Style.SplitWithFill]=(90,10)};
Check(Enum.GetValues<Style>().Where(Lighting.IsFacePattern).Order().SequenceEqual(patterns.Keys.Order()),"face pattern list");
foreach(var (style,(azimuth,elevation)) in patterns) Check(Lighting.Recipe(style).Elevation==elevation,"face pattern default key height");
foreach(var style in Enum.GetValues<Style>().Where(x=>!Lighting.IsFacePattern(x)&&x is not (Style.NeonCyberpunk or Style.BlackAndAmber))) Check(Lighting.Recipe(style).Elevation==25,"other styles keep their key height");
foreach(var (style,(azimuth,elevation)) in patterns)
foreach(var turn in new[]{0f,1.2f,-2.4f})
foreach(var pitch in new[]{0f,.3f})
foreach(var framing in Enum.GetValues<Framing>())
foreach(var alignment in new[]{Alignment.Camera,Alignment.Subject})
foreach(float yaw in new[]{-50f,-30f,-5f,0f,5f,30f,50f})
{
    var head=Quaternion.CreateFromAxisAngle(Vector3.UnitY,turn)*Quaternion.CreateFromAxisAngle(Vector3.UnitX,pitch);
    var actor=new Subject(new(4,1.6f,1),head,new(4,0,1),1.8f);
    var eye=actor.Head+3*Vector3.Transform(Vector3.UnitZ,head*Quaternion.CreateFromAxisAngle(Vector3.UnitY,yaw*MathF.PI/180));
    var settings=Lighting.Recipe(style) with {Framing=framing,Alignment=alignment};
    var mirror=Lighting.AutoMirror(actor,eye,settings);
    if(Lighting.PicksSide(style)) Check(Math.Abs(yaw)<10?mirror==null:mirror==(yaw>0),"pattern side faces the camera");
    else Check(mirror==null,"styles that work on either side keep Mirror");
    var rig=Lighting.Calculate(actor,eye,Vector3.UnitY,settings with {Mirror=mirror??false});
    var key=rig.Lamps.Single(l=>l.Role=="Key");
    var local=Vector3.Normalize(Vector3.Transform(key.Position-actor.Head,Quaternion.Inverse(head)));
    Check(Math.Abs(MathF.Asin(local.Y)*180/MathF.PI-elevation)<.1f,"pattern key height is measured at the face");
    Check(Math.Abs(Math.Abs(MathF.Atan2(local.X,local.Z)*180/MathF.PI)-azimuth)<.1f,"pattern key keeps its angle to the nose");
    if(mirror!=null) Check(MathF.Sign(local.X)!=MathF.Sign(yaw),"key is on the far side, so the shadowed cheek is visible");
    Check(key.Range>=Vector3.Distance(key.Position,actor.Body),"pattern key reaches the body");
    Check(key.CastsShadow&&key.ShadowNear is >.01f and <=.5f&&key.ShadowNear<Vector3.Distance(key.Position,actor.Head)/2,"pattern key casts the nose shadow");
    Check(rig.Lamps.Where(l=>l.Role!="Key").All(l=>!l.CastsShadow),"fill and rim add no second nose shadow");
    if(style==Style.Rembrandt) Check(rig.Lamps.Single(l=>l.Role=="Fill").Intensity is >0 and <.2f,"Rembrandt fill leaves the shadow side dark");
}
var blind=subject with {HasFace=false};
Check(Enum.GetValues<Style>().All(x=>Lighting.AutoMirror(blind,camera+Vector3.UnitX*3,new(){Style=x})==null),"manual target keeps the chosen side");
var sideCamera=subject.Head+Vector3.UnitX*4;
Near(Vector3.Normalize(Lighting.Calculate(blind,sideCamera,Vector3.UnitY,new(){Style=Style.Rembrandt}).Front),Vector3.UnitX,"manual target stays camera-relative");
Near(Lighting.Calculate(subject,sideCamera,Vector3.UnitY,new(){Style=Style.Rembrandt,Alignment=Alignment.World}).Front,Vector3.UnitZ,"fixed placement ignores the face");
Near(Vector3.Normalize(Lighting.Calculate(subject,sideCamera,Vector3.UnitY,new(){Style=Style.ThreePoint}).Front),Vector3.UnitX,"other styles stay camera-relative");
// Camera-placed contrast styles: with the head turned, Auto Light keeps the key well away from the nose.
foreach(var style in new[]{Style.ThreePoint,Style.LowKey,Style.Cinematic})
foreach(float yaw in new[]{-60f,-30f,-15f,15f,30f,60f})
{
    var eye=subject.Head+3*new Vector3(MathF.Sin(yaw*MathF.PI/180),0,MathF.Cos(yaw*MathF.PI/180));
    var settings=Lighting.Recipe(style);
    var mirror=Lighting.AutoMirror(subject,eye,settings);
    Check(mirror==(yaw<0),"camera-placed key moves off the nose");
    var key=Vector3.Normalize(Lighting.Calculate(subject,eye,Vector3.UnitY,settings with {Mirror=mirror!.Value}).Lamps.Single(l=>l.Role=="Key").Position-subject.Head);
    Check(MathF.Abs(MathF.Atan2(key.X,key.Z)*180/MathF.PI)>=Math.Abs(yaw)+39,"key is further from the nose than the camera is");
    Check(Lighting.AutoMirror(subject,eye,settings with {Alignment=Alignment.Subject})==null,"character placement keeps Mirror");
}
Check(Lighting.AutoMirror(subject,camera,new(){Style=Style.ThreePoint})==null,"front-on face keeps Mirror");
foreach(var style in new[]{Style.HighKey,Style.Rim,Style.NeonCyberpunk,Style.BlackAndAmber}) Check(Lighting.AutoMirror(subject,subject.Head+new Vector3(2,0,2),new(){Style=style})==null,"other styles keep Mirror");
foreach(var style in Enum.GetValues<Style>().Where(x=>!Lighting.IsFacePattern(x))) Check(Lighting.Calculate(subject,camera,Vector3.UnitY,new(){Style=style}).Lamps.All(l=>!l.CastsShadow&&l.ShadowNear==.01f),"other styles keep their shadow settings");
var normal=Lighting.Calculate(subject,camera,Vector3.UnitY,new());
var mirrored=Lighting.Calculate(subject,camera,Vector3.UnitY,new(){Mirror=true});
for(int i=0;i<normal.Lamps.Length;i++) Near(normal.Lamps[i].Position*new Vector3(-1,1,1),mirrored.Lamps[i].Position,"mirror");
foreach(var pos in new[]{subject.Head,subject.Head+Vector3.UnitY*4,subject.Head-Vector3.UnitY*4})
    Check(float.IsFinite(Lighting.Calculate(subject,pos,Vector3.UnitY,new()).Lamps[0].Position.Length()),"degenerate camera basis");
var off=Lighting.Calculate(subject,camera,Vector3.UnitY,new(){Brightness=0});
Check(off.Lamps.All(l=>l.Intensity==0),"brightness zero");
var serialized=JsonSerializer.Serialize(new Settings{Style=Style.Split,Mirror=true,Distance=2});
var restored=JsonSerializer.Deserialize<Settings>(serialized)!;
Check(restored.Style==Style.Split&&restored.Mirror&&restored.Distance==2,"preset round trip");
foreach(float invalid in new[]{float.NaN,float.PositiveInfinity,-1f,6f})
{
    bool rejected=false;try{new Settings{Brightness=invalid}.Validate();}catch(ArgumentException){rejected=true;}
    Check(rejected,"invalid preset rejected");
}
var actorA=new object();var actorB=new object();var removedActor=new object();
Check(SubjectSelection.Resolve(new[]{actorA},(object?)null,Array.Empty<object>())==actorA,"sole actor works without Brio selection");
Check(SubjectSelection.Resolve(new[]{actorA,actorB},(object?)null,Array.Empty<object>())==null,"multiple actors require a choice");
Check(SubjectSelection.Resolve(new[]{actorA,actorB},actorB,new[]{actorA})==actorB,"explicit subject persists across Brio selection changes");
Check(SubjectSelection.Resolve(new[]{actorA,actorB},actorB,Array.Empty<object>())==actorB,"subject persists when light or camera selected");
Check(SubjectSelection.Resolve(new[]{actorA,actorB},(object?)null,new[]{removedActor,actorB})==actorB,"selected actor after non-scene item resolves");
Check(SubjectSelection.Resolve(new[]{actorA,actorB},removedActor,new[]{actorA})==actorA,"removed subject resolves selected actor");
Check(SubjectSelection.Resolve(new[]{actorA,actorB},removedActor,Array.Empty<object>())==null,"removed subject with ambiguous scene needs choice");
Check(SubjectSelection.Resolve(new[]{actorA},removedActor,Array.Empty<object>())==actorA,"removed subject with sole replacement resolves");
Check(SubjectSelection.Resolve(Array.Empty<object>(),actorA,new[]{actorA})==null,"scene removal rejects stale references");
Check(SubjectSelection.Resolve(new[]{actorA,actorB},(object?)null,new[]{actorB,actorA})==actorB,"multi selection honors first selected actor");
var region=new ColorRegion(.3f,.15f,.7f,.85f);
byte[] Frame(Vector3 character,Vector3 background,int pitch=400)
{
    var data=new byte[pitch*64];
    for(int y=0;y<64;y++) for(int x=0;x<96;x++) {
        var c=region.Contains((x+.5f)/96,(y+.5f)/64)?character:background;
        int i=y*pitch+x*4;
        data[i]=(byte)Math.Clamp(MathF.Round(c.X*255),0,255);data[i+1]=(byte)Math.Clamp(MathF.Round(c.Y*255),0,255);data[i+2]=(byte)Math.Clamp(MathF.Round(c.Z*255),0,255);data[i+3]=255;
    }
    return data;
}
foreach(var character in new[]{new Vector3(.6f),AutoColor.Hsv(0,.7f,.8f),AutoColor.Hsv(.3f,.7f,.8f),AutoColor.Hsv(.65f,.7f,.8f)})
foreach(var background in new[]{new Vector3(.3f),AutoColor.Hsv(0,.6f,.7f),AutoColor.Hsv(.33f,.6f,.7f),AutoColor.Hsv(.66f,.6f,.7f)})
{
    var pal=AutoColor.Analyze(Frame(character,background),96,64,400,region);
    Check(Vector3.Distance(pal.Character,character)<.006f,"character region reads correct padded RGBA rows");
    Check(Vector3.Distance(pal.Background,background)<.006f,"background excludes character region");
    Check(pal.CharacterSamples>24 && pal.BackgroundSamples>48,"adequate samples recorded");
    Check(pal.Key.X>.95f && pal.Key.Y>.95f && pal.Key.Z>.95f,"face key remains near neutral");
    if(background.X!=background.Y) Check(AutoColor.HueDistance(AutoColor.Hue(pal.Rim),AutoColor.Hue(background))>.35f,"rim separates from chromatic background");
    var baseRig=Lighting.Calculate(subject,camera,Vector3.UnitY,new());
    var autoRig=AutoColor.Apply(baseRig,pal,1);
    var disabled=AutoColor.Apply(baseRig,pal,0);
    for(int i=0;i<baseRig.Lamps.Length;i++) {
        Near(autoRig.Lamps[i].Position,baseRig.Lamps[i].Position,"auto color retains geometry");
        Near(disabled.Lamps[i].Color,baseRig.Lamps[i].Color,"zero auto color strength retains original");
        Check(autoRig.Lamps[i].Intensity==baseRig.Lamps[i].Intensity,"auto color retains intensity");
        var c=autoRig.Lamps[i].Color;
        Check(float.IsFinite(c.Length())&&c.X>=0&&c.Y>=0&&c.Z>=0&&c.X<=1&&c.Y<=1&&c.Z<=1,"palette RGB bounded");
    }
}
foreach(var frame in new[]{Frame(Vector3.Zero,Vector3.Zero),Frame(Vector3.One,Vector3.One)}) {
    bool rejected=false;try{AutoColor.Analyze(frame,96,64,400,region);}catch(ArgumentException){rejected=true;}
    Check(rejected,"black or clipped capture rejected instead of inventing palette");
}
bool invalidPitch=false;try{AutoColor.Analyze(Frame(new(.6f),new(.3f)),96,64,80,region);}catch(ArgumentException){invalidPitch=true;}
Check(invalidPitch,"bad row pitch rejected");
bool invalidRegion=false;try{AutoColor.Analyze(Frame(new(.6f),new(.3f)),96,64,400,new ColorRegion(2,2,3,3));}catch(ArgumentException){invalidRegion=true;}
Check(invalidRegion,"offscreen subject rejected");
var autoSettings=JsonSerializer.Deserialize<Settings>(JsonSerializer.Serialize(new Settings{AutoColor=true,AutoColorStrength=.6f}))!;
Check(autoSettings.AutoColor&&autoSettings.AutoColorStrength==.6f,"auto color preferences persist");
{
    var white=new LampLook(new(6),1); var red=new LampLook(new(6,.1f,.1f),.4f); var warm=new LampLook(new(7,6,4),1); var bright=white with {Intensity=1.5f};
    Check(LampLook.Resolve(null,red,white)==white,"a new lamp gets the rig's color and brightness");
    var kept=red; for(int i=0;i<100;i++) kept=LampLook.Resolve(white,kept,white);
    Check(kept==red,"a color and brightness picked by hand survive live follow");
    Check(LampLook.Resolve(white,red,warm)==new LampLook(warm.Color,.4f),"changing the rig's color replaces the color but keeps the brightness");
    Check(LampLook.Resolve(white,red,bright)==new LampLook(red.Color,1.5f),"changing the rig's brightness keeps the color");
    Check(LampLook.Resolve(white,white,warm)==warm && LampLook.Resolve(white,red,white with {Intensity=1.0000001f})==red,"an untouched lamp follows the rig, and rounding is not a change");
    Check(white.Matches(white) && !white.Matches(red) && !white.Matches(bright),"a lamp edited by hand is recognized");
}
{
    // A lamp under Live follow: the character drifts, so the rig asks for a slightly different place every time.
    static LampPlace Rigged(int i)=>new(new(i*.01f,1.5f,2),LampAim.Toward(new(i*.01f,1.5f,2),Vector3.Zero,Vector3.UnitY),3+i*.01f,.05f,17);
    static (LampPlace Lamp,LampPlace? Given) Follow(LampPlace lamp,LampPlace? given,int from,int to) {
        for(int i=from;i<to;i++) (lamp,given)=LampPlace.Resolve(given,lamp,Rigged(i),false);
        return (lamp,given);
    }
    var (lamp,given)=Follow(default,null,0,50);
    Check(lamp==Rigged(49),"an untouched lamp follows the character");
    var moved=lamp with {Position=new(4,1,4)}; var (kept,keptGiven)=Follow(moved,given,50,150);
    Check(kept.Position==moved.Position && kept.Rotation==moved.Rotation && kept.Range==Rigged(149).Range,"a lamp moved by hand stays there under Live follow, and its range still updates");
    Check(keptGiven!.Value.Moved(kept) && !keptGiven.Value.Matches(kept),"a moved lamp is recognized as moved");
    var turned=lamp with {Rotation=Quaternion.CreateFromYawPitchRoll(1,.2f,0)};
    Check(Follow(turned,given,50,150).Lamp.Rotation==turned.Rotation,"a lamp turned by hand stays turned");
    var near=Follow(lamp with {Range=1.2f,ShadowNear=.3f,ShadowFar=9},given,50,150).Lamp;
    Check(near.Range==1.2f && near.ShadowNear==.3f && near.ShadowFar==9 && near.Position==Rigged(149).Position,"range and shadow planes set by hand stay while the lamp follows");
    Check(LampPlace.Resolve(keptGiven,kept,Rigged(7),true)==(Rigged(7),Rigged(7)),"laying the lights out again replaces a moved lamp");
    var (back,_)=Follow(kept with {Position=keptGiven.Value.Position},keptGiven,150,160);
    Check(back==Rigged(159),"a lamp put back with undo follows again");
    Check(!lamp.Moved(lamp with {Rotation=-lamp.Rotation}) && !lamp.Moved(lamp with {Position=lamp.Position+new Vector3(1e-6f)}),"the same turn and rounding are not a move");

    var plain=new LampFinish(LightFalloff.Quadratic,1,110,false); var edited=new LampFinish(LightFalloff.Linear,.2f,40,true);
    Check(LampFinish.Resolve(null,edited,plain)==plain && LampFinish.Resolve(plain,edited,plain)==edited,"falloff and shadows set by hand stay");
    Check(LampFinish.Resolve(plain,edited with {CastsShadow=false},plain with {CastsShadow=true})==edited,"the tab's shadow switch still works on an edited lamp");

    var s=new Settings(); var layout=RigLayout.Of(s);
    Check(RigLayout.Of(s with {Brightness=2,Warmth=1,Fill=.9f,AutoColor=true,CharacterShadows=true,Focus=true,BeamWidth=20})==layout,"brightness, color and shadow settings do not move the lights");
    Check(new[]{s with {Style=Style.Split},s with {Distance=2},s with {Elevation=5},s with {Mirror=true},s with {Framing=Framing.FullBody},s with {Alignment=Alignment.World}}.All(x=>RigLayout.Of(x)!=layout),"settings that place the lights lay them out again");
}
{
    // Light on a wall 2 m behind the character, with the terms of the game's light shaders.
    var eye=new Vector3(0,1.55f,4); var person=new Subject(new(0,1.55f,0),Quaternion.Identity,Vector3.Zero,1.7f);
    static float Lit(Rig rig,Lamp lamp,LampBeam beam,Vector3 at,Vector3 normal) {
        var way=at-lamp.Position; float r=way.Length(); way/=r;
        if(beam.Type==LampBeam.Spot && Vector3.Dot(way,Vector3.Normalize(rig.Target-lamp.Position))<MathF.Cos(beam.Cone*MathF.PI/360)) return 0;
        return lamp.Intensity*Math.Max(0,1-r*r/(lamp.Range*lamp.Range))/r*Math.Max(0,-Vector3.Dot(way,normal));
    }
    static float Wall(Rig rig,Func<Lamp,LampBeam> beam) {
        float sum=0; for(float x=-2.5f;x<=2.5f;x+=.1f) for(float y=0;y<=3;y+=.1f) foreach(var l in rig.Lamps) sum+=Lit(rig,l,beam(l),new(x,y,-2),Vector3.UnitZ);
        return sum;
    }
    var three=new Settings(); var focus=new Settings{Focus=true}; var plain=Lighting.Calculate(person,eye,Vector3.UnitY,three);
    float open=Wall(plain,l=>LampBeam.For(plain,l,three));
    float keyOnly=Wall(plain,l=>l.Role=="Key"?new(LampBeam.Spot,20,1):LampBeam.For(plain,l,three));
    Check(keyOnly>open*.6f,"narrowing only the key leaves most of the light on a wall behind the character");
    foreach(var style in Enum.GetValues<Style>()) foreach(var framing in Enum.GetValues<Framing>()) {
        var set=focus with {Style=style,Framing=framing,Elevation=Lighting.Recipe(style).Elevation}; var rig=Lighting.Calculate(person,eye,Vector3.UnitY,set);
        float before=Wall(rig,l=>LampBeam.For(rig,l,set with {Focus=false})), after=Wall(rig,l=>LampBeam.For(rig,l,set));
        Check(after<=before*.7f || before<1e-3f,$"focus keeps light off the wall: {style} {framing} {after/before:0.00}");
        // The target and the head stay lit exactly as before by every lamp.
        Check(rig.Lamps.All(l=>new[]{rig.Target,person.Head}.All(p=>{var n=-Vector3.Normalize(p-l.Position);
            return MathF.Abs(Lit(rig,l,LampBeam.For(rig,l,set),p,n)-Lit(rig,l,new(LampBeam.Point,90,1),p,n))<1e-6f;})),$"focus leaves the head lit: {style} {framing}");
        Check(rig.Lamps.All(l=>LampBeam.For(rig,l,set) is {Type:LampBeam.Spot,Angle:>0,Smoothing:>0} b && b.Cone<=LampBeam.MaxWidth+.01f),"focused beams stay in the game's limits");
    }
    var point=new LampBeam(LampBeam.Point,90,1); var beam=new LampBeam(LampBeam.Spot,37.5f,12.5f); var hand=new LampBeam(LampBeam.Spot,12,3);
    Check(LampBeam.Resolve(null,hand,point,false)==(point,point) && LampBeam.Resolve(point,point,beam,true)==(beam,beam),"switching focus on turns every light into a beam");
    Check(LampBeam.Resolve(point,hand,point,false)==(hand,point) && LampBeam.Resolve(beam,hand,beam with {Angle=37.6f},false)==(hand,beam),"a type or cone set by hand survives updates");
    Check(LampBeam.Resolve(point,hand,beam,true).Use==beam && LampBeam.Resolve(beam,beam,point,true).Use==point,"changing the focus settings replaces it");
    bool refused=false; try { new Settings{BeamWidth=float.NaN}.Validate(); } catch(ArgumentException) { refused=true; }
    Check(refused && !System.Text.Json.JsonSerializer.Deserialize<Settings>("{}")!.Focus,"a bad width is refused and older presets keep their look");
}
{
    // Double rim: a dim face light and a strong light behind each shoulder.
    foreach(var alignment in Enum.GetValues<Alignment>()) foreach(var framing in Enum.GetValues<Framing>()) foreach(bool mirror in new[]{false,true})
    foreach(float around in new[]{0f,.8f,2.6f,-1.9f}) foreach(float turn in new[]{0f,1.4f,3f}) {
        var person=subject with {Rotation=Quaternion.CreateFromAxisAngle(Vector3.UnitY,turn)};
        var eye=person.Head+4*new Vector3(MathF.Sin(around),0,MathF.Cos(around));
        var set=new Settings{Style=Style.DoubleRim,Alignment=alignment,Framing=framing,Mirror=mirror,RearLeft=0xFF0000,RearRight=0x0000FF};
        var rig=Lighting.Calculate(person,eye,Vector3.UnitY,set); var seenRight=Vector3.Normalize(Vector3.Cross(Vector3.UnitY,eye-person.Head));
        Lamp L(string role)=>rig.Lamps.Single(l=>l.Role==role);
        var left=L(RearLights.LeftRole); var right=L(RearLights.RightRole);
        Near(left.Color,Vector3.UnitX,"left rim has the left color"); Near(right.Color,Vector3.UnitZ,"right rim has the right color");
        Check(Vector3.Dot(left.Position-right.Position,seenRight)<0,"left rim is on the left of the picture, whatever the placement");
        Check(new[]{left,right}.All(l=>Vector3.Dot(Vector3.Normalize(l.Position-rig.Target),rig.Front)<-.4f&&l.Position.Y>rig.Target.Y),"rear lights are behind and above");
        Check(Vector3.Dot(L("Key").Position-rig.Target,rig.Front)>0 && L("Key").Intensity<left.Intensity*.3f && L("Fill").Intensity<L("Key").Intensity,"the face light is dimmer than the rear lights");
        if(alignment==Alignment.Camera) Check(new[]{left,right}.All(l=>MathF.Abs(Vector3.Dot(l.Position-rig.Target,seenRight))>.5f*Vector3.Distance(l.Position,rig.Target)),"each edge gets its own light");
    }
    Check(Lighting.StyleNames.Length==Enum.GetValues<Style>().Length && Lighting.Descriptions.Length==Lighting.StyleNames.Length && (int)Style.DoubleRim==12,"every style has a name and older presets keep their numbers");
    foreach(var pair in RearLights.Pairs) {
        Check(RearLights.ToRgb(RearLights.ToColor(pair.Left))==pair.Left && RearLights.ToRgb(RearLights.ToColor(pair.Right))==pair.Right,"rear colors survive the round trip");
        var set=new Settings{Style=Style.DoubleRim,RearFromScene=false,RearLeft=pair.Right,RearRight=pair.Left};
        Check(RearLights.Pairs[RearLights.PairOf(set)]==pair && JsonSerializer.Deserialize<Settings>(JsonSerializer.Serialize(set))==set,"a swapped pair is recognized and saved");
        Check(!RearLights.NeedsSample(set) && RearLights.NeedsSample(set with {RearFromScene=true}) && !RearLights.NeedsSample(set with {RearFromScene=true,Style=Style.Rim}),"only scene colors need a sample");
    }
    Check(RearLights.PairOf(new(){RearLeft=0x123456})==-1,"colors picked by hand are no pair");
    bool refused=false; try { new Settings{RearLeft=0x1000000}.Validate(); } catch(ArgumentException) { refused=true; } Check(refused,"a bad color is refused");
    static float Light(Vector3 c)=>Vector3.Dot(c*c,new(.2126f,.7152f,.0722f))*MathF.Pow(RearLights.Balance(c),2);
    foreach(var pair in RearLights.Pairs) { float a=Light(RearLights.ToColor(pair.Left)),b=Light(RearLights.ToColor(pair.Right)); Check(MathF.Max(a,b)/MathF.Min(a,b)<2.6f,$"the two sides of {pair.Name} look about as strong"); }

    // Dark walls with small lamps, one kind on each side.
    static (Vector3,Vector3) Scene(Vector3 wall,Vector3 left,Vector3 right,Vector3? extra=null) {
        var list=new List<(Vector3,float)>();
        for(int i=0;i<4000;i++) { float u=(i%100+.5f)/100; bool lamp=i%17==0; list.Add((lamp?(extra is {} e&&u>.5f&&i%34==0?e:u<.5f?left:right):wall,u)); }
        return RearLights.Pick(list,.5f);
    }
    var wallColor=new Vector3(.09f,.06f,.12f); var amber=new Vector3(1,.6f,.2f); var blue=new Vector3(.2f,.5f,.95f); var pink=new Vector3(.95f,.3f,.7f);
    foreach(var (a,b) in new[]{(amber,blue),(blue,amber),(pink,blue),(amber,pink)}) {
        var (l,r)=Scene(wallColor,a,b);
        Check(AutoColor.HueDistance(AutoColor.Hue(l),AutoColor.Hue(a))<.05f && AutoColor.HueDistance(AutoColor.Hue(r),AutoColor.Hue(b))<.05f,"each rear light takes the lamps on its side, not the dark wall");
        Check(MathF.Max(l.X,MathF.Max(l.Y,l.Z))==1 && MathF.Max(r.X,MathF.Max(r.Y,r.Z))==1,"scene colors come at full brightness");
    }
    var (one,two)=Scene(wallColor,amber,amber,new(.5f,.3f,1));
    Check(AutoColor.HueDistance(AutoColor.Hue(one),AutoColor.Hue(amber))<.05f && AutoColor.HueDistance(AutoColor.Hue(two),AutoColor.Hue(new(.5f,.3f,1)))<.06f,"a clear second color goes to its own side");
    var (same,also)=Scene(wallColor*.5f,amber,amber);
    Check(AutoColor.HueDistance(AutoColor.Hue(same),AutoColor.Hue(also))<.03f,"one color on both sides stays one color");
    var (gray,grey)=Scene(new(.3f),new(.8f),new(.7f));
    Check(new[]{gray,grey}.All(c=>MathF.Min(c.X,MathF.Min(c.Y,c.Z))>.85f),"a colorless scene gives white rear lights");
    var (only,copy)=RearLights.Pick([(amber,.1f),(amber,.2f)],.5f); Near(only,copy,"a side without background copies the other");
    Near(RearLights.Pick([],.5f).Left,Vector3.One,"no background gives white");
    Check(new ColorSampleMask(null,[]).Center==.5f && new ColorSampleMask(new ColorRegion(.8f,.1f,1,.9f),[]).Center==.8f && Math.Abs(new ColorSampleMask(null,[new(new(.3f,.2f),new(.4f,.8f),.05f)]).Center-.35f)<.001f,"the picture is split at the character");
    var sampled=new ScenePalette(Vector3.One,Vector3.One,Vector3.UnitX,Vector3.UnitY,Vector3.UnitZ,99,99){Left=Vector3.UnitX,Right=Vector3.UnitZ};
    var scene=new Settings{Style=Style.DoubleRim}; var used=RearLights.WithScene(scene,sampled);
    Check(used.RearLeft==0xFF0000 && used.RearRight==0x0000FF && RearLights.WithScene(scene with {RearFromScene=false},sampled).RearLeft==scene.RearLeft,"scene colors reach the rear lights only when asked");
    var painted=AutoColor.Apply(Lighting.Calculate(subject,camera,Vector3.UnitY,used),sampled,1);
    Near(painted.Lamps.Single(l=>l.Role==RearLights.LeftRole).Color,Vector3.UnitX,"Auto Color leaves the rear lights alone"); Near(painted.Lamps.Single(l=>l.Role=="Fill").Color,Vector3.UnitY,"Auto Color still colors the fill");
    Check(AutoColor.ForMode(sampled,ColorMode.MatchScene).Left==sampled.Left,"the color aim keeps the rear colors");
}
Near(LightColorEncoding.ToEngine(Vector3.One),new Vector3(6),"Brio white requires engine RGB six");
Near(LightColorEncoding.ToEngine(new Vector3(1,.5f,.25f)),new Vector3(6,1.5f,.375f),"Brio channel conversion squares each component");
Check(MathF.Round(LightColorEncoding.ToDisplay(Vector3.One).X*255)==104,"reproduces reported 104 channel from old unencoded white");
foreach(var channel in new[]{0f,.05f,.25f,.5f,.8f,1f,1.25f})
{
    var display=new Vector3(channel,channel*.7f,channel*.3f);
    Near(LightColorEncoding.ToDisplay(LightColorEncoding.ToEngine(display)),display,"Brio RGB round trip including HDR");
}
foreach(var style in Enum.GetValues<Style>()) {
    var rig=Lighting.Calculate(subject,camera,Vector3.UnitY,new Settings{Style=style});
    foreach(var lamp in rig.Lamps) Near(LightColorEncoding.ToDisplay(LightColorEncoding.ToEngine(lamp.Color)),lamp.Color,"style RGB matches actual Brio editor");
}
var closeupMask=new ColorSampleMask(null,[new(new(-.4f,1.3f),new(1.2f,-.2f),.08f)]);
var closeupFrame=new byte[96*64*4];
for(int y=0;y<64;y++) for(int x=0;x<96;x++) {
    var c=closeupMask.Contains((x+.5f)/96,(y+.5f)/64)?new Vector3(.2f,.3f,.7f):new Vector3(.6f,.45f,.4f);
    int i=(y*96+x)*4;closeupFrame[i]=(byte)(c.X*255);closeupFrame[i+1]=(byte)(c.Y*255);closeupFrame[i+2]=(byte)(c.Z*255);closeupFrame[i+3]=255;
}
bool bboxFailed=false;try{AutoColor.Analyze(closeupFrame,96,64,96*4,new ColorRegion(0,0,1,1));}catch(ArgumentException ex){bboxFailed=ex.Message.Contains("background 0");}
Check(bboxFailed,"full-frame bounding rectangle reproduces zero background failure");
var closeupPalette=AutoColor.Analyze(closeupFrame,96,64,96*4,closeupMask);
Check(closeupPalette.CharacterSamples>=24 && closeupPalette.BackgroundSamples>=48,"offscreen diagonal body keeps visible background samples");
Check(closeupPalette.Character.Z>closeupPalette.Character.X,"diagonal mask recovers character hue");
Check(closeupPalette.Background.X>closeupPalette.Background.Z,"diagonal mask recovers background hue");
Check(!closeupMask.Contains(.95f,.95f),"mask does not consume empty bounding-box corners");
var perspective=Matrix4x4.CreatePerspectiveFieldOfView(1,16f/9,.1f,100);
Check(ColorSampleMask.Project(new Vector3(0,0,-2),perspective,out var centerUv)&&Vector2.Distance(centerUv,new(.5f))<.0001f,"projection maps center correctly");
Check(!ColorSampleMask.Project(new Vector3(0,0,2),perspective,out _),"projection rejects points behind camera");
if(args.Length==1) {
    var suppliedMask=new ColorSampleMask(null,[
        new(new(.74f,.19f),new(.63f,.3f),.085f),
        new(new(.63f,.3f),new(.38f,.78f),.12f),
        new(new(.52f,.32f),new(.35f,.34f),.045f),
        new(new(.35f,.34f),new(.28f,.045f),.045f),
        new(new(.66f,.4f),new(.75f,.69f),.05f),
        new(new(.75f,.69f),new(.9f,.48f),.045f)],3834f/2080);
    var supplied=AutoColor.Analyze(File.ReadAllBytes(args[0]),3834,2080,3834*4,suppliedMask);
    Check(supplied.CharacterSamples>=24&&supplied.BackgroundSamples>=48,"supplied screenshot accepts an approximate visible body mask");
    Console.WriteLine($"Screenshot diagnostic: character={supplied.CharacterSamples}, background={supplied.BackgroundSamples}. Manually annotated segments, not a runtime skeleton capture.");
}
// The styles from the 24-setup chart (rc28): split with fill, flat, badger, hair light, broad lighting and a background light.
{
    var front=Vector3.Normalize(camera-subject.Head); var seenRight=Vector3.Normalize(Vector3.Cross(Vector3.UnitY,camera-subject.Head));
    Check((int)Style.SplitWithFill==13 && (int)Style.HairLight==16,"new styles go after the old ones");
    foreach(bool mirror in new[]{false,true}) {
        var rig=Lighting.Calculate(subject,camera,Vector3.UnitY,new Settings{Style=Style.SplitWithFill,Mirror=mirror});
        Lamp L(string role)=>rig.Lamps.Single(l=>l.Role==role);
        Check(MathF.Abs(L("Fill").Intensity-.3f*Settings.DefaultBrightness)<1e-4f && L("Fill").Intensity>Lighting.Calculate(subject,camera,Vector3.UnitY,new Settings{Style=Style.Split}).Lamps.Single(l=>l.Role=="Fill").Intensity*5,"split with fill gives the dark side a real fill");
        Check(Vector3.Dot(L("Key").Position-subject.Head,seenRight)*Vector3.Dot(L("Fill").Position-subject.Head,seenRight)<0 && L("Rim").Intensity==0,"the fill is on the dark side and there is no rim");
        var flat=Lighting.Calculate(subject,camera,Vector3.UnitY,new Settings{Style=Style.Flat,Mirror=mirror});
        Lamp F(string role)=>flat.Lamps.Single(l=>l.Role==role);
        Check(MathF.Abs(F("Key").Intensity-F("Fill").Intensity)<1e-4f && F("Rim").Intensity==0,"flat light has two equal lights");
        Near((F("Key").Position-subject.Head)*new Vector3(-1,1,1),F("Fill").Position-subject.Head,"flat light is the same on both sides");
        var badger=Lighting.Calculate(subject,camera,Vector3.UnitY,new Settings{Style=Style.Badger,Mirror=mirror});
        Lamp B(string role)=>badger.Lamps.Single(l=>l.Role==role);
        Check(B("Left side").Intensity==B("Right side").Intensity && new[]{B("Left side"),B("Right side")}.All(l=>Vector3.Dot(l.Position-subject.Head,front)<0),"badger has two equal lights a little behind");
        Check(Vector3.Dot(B("Left side").Position-B("Right side").Position,seenRight)<0 && Vector3.Dot(B("Fill").Position-subject.Head,front)>0,"badger sides are named as the camera sees them, with a front fill");
        var hair=Lighting.Calculate(subject,camera,Vector3.UnitY,new Settings{Style=Style.HairLight,Mirror=mirror});
        var top=hair.Lamps.Single(l=>l.Role=="Hair"); var to=Vector3.Normalize(top.Position-subject.Head);
        Check(hair.Lamps.All(l=>l.Role!="Rim") && Vector3.Dot(to,front)<-.5f && to.Y>.8f && MathF.Abs(top.Intensity-.65f*Settings.DefaultBrightness)<1e-4f,"the hair light is above and behind the head, set by Rim");
    }
    var turned=subject with {Rotation=Quaternion.CreateFromAxisAngle(Vector3.UnitY,.6f)};
    foreach(var style in new[]{Style.Rembrandt,Style.Loop,Style.Split,Style.SplitWithFill}) {
        var shortSide=Lighting.AutoMirror(turned,camera,new Settings{Style=style}); var broadSide=Lighting.AutoMirror(turned,camera,new Settings{Style=style,Broad=true});
        Check(shortSide!=null && broadSide==!shortSide,"broad lighting picks the other cheek");
    }
    Check(Lighting.AutoMirror(subject,camera,new Settings{Style=Style.Split,Broad=true})==null,"a face toward the camera keeps its side, short or broad");
    foreach(var style in Enum.GetValues<Style>()) foreach(var alignment in Enum.GetValues<Alignment>()) {
        var set=new Settings{Style=style,Alignment=alignment,Background=1.5f}; var rig=Lighting.Calculate(turned,camera,Vector3.UnitY,set);
        var plain=Lighting.Calculate(turned,camera,Vector3.UnitY,set with {Background=0});
        var back=rig.Lamps[^1];
        Check(rig.Lamps.Length==plain.Lamps.Length+1 && back.Role=="Background" && plain.Lamps.All(l=>l.Aim==null),"the background light is one more lamp");
        Check(Vector3.Dot(back.Position-turned.Head,front)<0 && Vector3.Distance(back.Aim!.Value,camera)>Vector3.Distance(back.Position,camera)+3,"it stands behind the character and points further away");
        Check(MathF.Abs(back.Intensity-1.5f*Settings.DefaultBrightness)<1e-4f && LampBeam.For(rig,back,set) is {Type:LampBeam.Spot} b && b.Cone>=LampBeam.MaxWidth-.01f && LampBeam.For(rig,back,set with {Focus=true}).Cone>=LampBeam.MaxWidth-.01f,"it is a wide beam, with Focus or without");
        if(style!=Style.DoubleRim) Near(AutoColor.Apply(rig,new ScenePalette(Vector3.One,Vector3.One,Vector3.UnitX,Vector3.UnitY,Vector3.UnitZ,10,10),1).Lamps[^1].Color,back.Color,"Auto Color leaves the background light alone");
        var shift=new Vector3(5,-2,9); var moved=Lighting.Calculate(turned with {Head=turned.Head+shift,Body=turned.Body+shift},camera+shift,Vector3.UnitY,set);
        Near(moved.Lamps[^1].Position,back.Position+shift,"the background light moves with the scene"); Near(moved.Lamps[^1].Aim!.Value,back.Aim.Value+shift,"and so does where it points");
    }
    Check(Lighting.Calculate(subject,camera,Vector3.UnitY,new Settings{Background=1,Brightness=0}).Lamps.All(l=>l.Intensity==0),"brightness zero also dims the background light");
    bool tooBright=false; try { new Settings{Background=Settings.MaxBackground+.1f}.Validate(); } catch(ArgumentException) { tooBright=true; }
    var old=JsonSerializer.Deserialize<Settings>("{\"Style\":1}")!;
    Check(tooBright && old.Background==0 && !old.Broad,"older presets have no background light and stay short");
    var both=new Settings{Style=Style.Badger,Broad=true,Background=2}; Check(JsonSerializer.Deserialize<Settings>(JsonSerializer.Serialize(both))==both,"broad and background light are saved in presets");
}
// Quick brightness steps (rc30).
Check(Settings.BrightnessLevels.Zip(Settings.BrightnessLevels.Skip(1)).All(z=>z.First<z.Second) && Settings.BrightnessLevels.Select((x,k)=>Settings.NearestLevel(x)==k).All(x=>x),"each quick step is its own, in order");
Check(Settings.BrightnessLevels.Contains(Settings.DefaultBrightness) && new Settings().Brightness==Settings.DefaultBrightness && Settings.DefaultBrightness<1,"Auto Light starts dimmer, on one of the steps");
Check(Settings.NearestLevel(0)==0 && Settings.NearestLevel(5)==Settings.BrightnessLevels.Length-1 && Settings.NearestLevel(.12f)==0 && Settings.NearestLevel(.7f)==Settings.BrightnessLevels.Length-2,"a brightness between steps shows the nearest one");
Check(MathF.Abs(Lighting.Recipe(Style.NeonCyberpunk).Brightness/Settings.DefaultBrightness-.65f)<.01f && MathF.Abs(Lighting.Recipe(Style.BlackAndAmber).Brightness/Settings.DefaultBrightness-.7f)<.01f && Lighting.Recipe(Style.Rembrandt).Brightness==Settings.DefaultBrightness,"style recipes keep their brightness next to the default");
Check((int)Style.Cinematic==9 && (int)Style.NeonCyberpunk==10 && (int)Style.BlackAndAmber==11,"appended recipe IDs preserve older JSON presets");
foreach(var recipeStyle in new[]{Style.NeonCyberpunk,Style.BlackAndAmber}) {
    var recipe=Lighting.Recipe(recipeStyle);recipe.Validate();
    Check(!recipe.AutoColor,"recipe defaults retain authored colors");
    var recipeRig=Lighting.Calculate(subject,camera,Vector3.UnitY,recipe);
    Check(recipeRig.Lamps.Length==3 && recipeRig.Lamps.All(l=>l.Falloff==LightFalloff.Cubic),"recipes have three cubic-falloff lights");
    var key=recipeRig.Lamps.Single(l=>l.Role=="Key");var rim=recipeRig.Lamps.Single(l=>l.Role=="Rim");
    if(recipeStyle==Style.NeonCyberpunk) {
        var fill=recipeRig.Lamps.Single(l=>l.Role=="Fill");
        Check(key.Position.X<recipeRig.Target.X && fill.Position.X>recipeRig.Target.X,"neon left key and right counterlight");
        Check(rim.Position.Z<recipeRig.Target.Z && rim.Position.Y>recipeRig.Target.Y,"neon elevated rear highlight");
    } else {
        Near(key.Color,Vector3.One,"amber uses neutral facial key");
        Check(key.Intensity<rim.Intensity && Vector3.Distance(key.Position,recipeRig.Target)<Vector3.Distance(rim.Position,recipeRig.Target),"amber key is dimmer and closer than amber rim");
        Check(rim.Color.X>rim.Color.Y && rim.Color.Y>rim.Color.Z,"amber rim channel order");
    }
    var recipeReloaded=JsonSerializer.Deserialize<Settings>(JsonSerializer.Serialize(recipe))!;
    Check(recipeReloaded==recipe,"recipe settings round trip");
}
foreach(float hue in new[]{0f,.15f,.35f,.65f,.85f}) {
    var color=AutoColor.Hsv(hue,.6f,.7f);
    var sceneMatch=AutoColor.Analyze(Frame(new(.6f),color),96,64,400,new ColorSampleMask(region,[]),ColorMode.MatchScene);
    Check(AutoColor.HueDistance(AutoColor.Hue(sceneMatch.Rim),hue)<.02f,"match scene rim retains background hue instead of its complement");
    Check(AutoColor.HueDistance(AutoColor.Hue(sceneMatch.Fill),hue)<.02f,"match scene fill retains background hue");
    Check(Math.Min(sceneMatch.Key.X,Math.Min(sceneMatch.Key.Y,sceneMatch.Key.Z))>=.939f,"match scene facial key stays restrained");
}
var scenePreferences=JsonSerializer.Deserialize<Settings>("{\"Style\":9,\"Brightness\":0.5}")!;
Check(scenePreferences.ColorMode==ColorMode.SeparateFromBackground && !scenePreferences.CharacterShadows,"old JSON keeps previous color mode and default shadows");
var extendedPreferences=new Settings{ColorMode=ColorMode.MatchScene,CharacterShadows=true};
Check(JsonSerializer.Deserialize<Settings>(JsonSerializer.Serialize(extendedPreferences))==extendedPreferences,"scene mode and shadow preference persist");
var singleGroup=GroupLighting.Calculate(new[]{subject},camera,Vector3.UnitY,new());
var singleRig=Lighting.Calculate(subject,camera,Vector3.UnitY,new());
for(int i=0;i<singleRig.Lamps.Length;i++) Near(singleGroup.Lamps[i].Position,singleRig.Lamps[i].Position,"one-member group equals solo lighting");
foreach(var style in Enum.GetValues<Style>()) foreach(float span in new[]{.5f,3f,9f}) {
    var members=new[]{subject with {Head=subject.Head-new Vector3(span,0,0),Body=subject.Body-new Vector3(span,0,0)},
        subject with {Head=subject.Head+new Vector3(span,0,0),Body=subject.Body+new Vector3(span,0,0),Size=.8f}};
    var options=new Settings{Style=style,Framing=Framing.HalfBody};
    var groupRig=GroupLighting.Calculate(members,camera,Vector3.UnitY,options);
    Check(Math.Abs(groupRig.Target.X)<.0001f,"group centered between members");
    Check(groupRig.Lamps.Length is >=2 and <=4,"group uses bounded shared rig");
    foreach(var lamp in groupRig.Lamps) foreach(var member in members)
        Check(lamp.Range>=Vector3.Distance(lamp.Position,member.Head),"every member head is within nominal light range");
    var shift=new Vector3(7,-3,12);
    var shifted=GroupLighting.Calculate(members.Select(m=>m with {Head=m.Head+shift,Body=m.Body+shift}).ToArray(),camera+shift,Vector3.UnitY,options);
    for(int i=0;i<groupRig.Lamps.Length;i++) Near(groupRig.Lamps[i].Position+shift,shifted.Lamps[i].Position,"group translation equivariance");
}
foreach(int count in new[]{0,9}) {
    bool rejected=false;try{GroupLighting.Calculate(Enumerable.Repeat(subject,count).ToArray(),camera,Vector3.UnitY,new());}catch(ArgumentException){rejected=true;}
    Check(rejected,"empty and over-limit groups rejected");
}
var eightMembers=Enumerable.Range(0,8).Select(i=>subject with {Head=subject.Head+new Vector3(i,0,0),Body=subject.Body+new Vector3(i,0,0)}).ToArray();
Check(GroupLighting.Calculate(eightMembers,camera,Vector3.UnitY,new()).Lamps.Length==3,"eight-member group accepted");
var turnedPair=new[]{new Subject(new(0,1.6f,0),Quaternion.CreateFromAxisAngle(Vector3.UnitY,1f),Vector3.Zero,1.8f),new Subject(new(1,1.6f,0),Quaternion.Identity,new(1,0,0),1.8f)};
Check(GroupLighting.Calculate(turnedPair,camera,Vector3.UnitY,new(){Style=Style.Loop}).Front.X>.5f,"group pattern follows the first face");
Near(Vector3.Normalize(GroupLighting.Calculate(turnedPair.Select(x=>x with {HasFace=false}).ToArray(),camera,Vector3.UnitY,new(){Style=Style.Loop}).Front),Vector3.Normalize(camera-new Vector3(.5f,1.6f,0)),"group without faces stays camera-relative");
var leftMask=new SampleSegment(new(.2f,.2f),new(.2f,.8f),.06f);
var rightMask=new SampleSegment(new(.8f,.2f),new(.8f,.8f),.06f);
var unionMask=new ColorSampleMask(null,[leftMask,rightMask]);
Check(unionMask.Contains(.2f,.5f)&&unionMask.Contains(.8f,.5f)&&!unionMask.Contains(.5f,.5f),"group sample mask includes both actors and leaves the gap as background");
// Installer identity: only a loaded Brio conflicts, and this build never conflicts with itself.
Check(PluginIdentity.Conflicts("Brio",true)&&PluginIdentity.Conflicts("brio",true),"loaded Brio conflicts");
Check(!PluginIdentity.Conflicts("Brio",false),"installed but disabled Brio does not conflict");
Check(!PluginIdentity.Conflicts(PluginIdentity.InternalName,true)&&!PluginIdentity.Conflicts("BrioHelper",true)&&!PluginIdentity.Conflicts(null,true),"other plugins do not conflict");
var importRoot=Path.Combine(Path.GetTempPath(),"PortraitLight.Checks-"+Guid.NewGuid().ToString("N"));
try
{
    var configDirectory=Path.Combine(importRoot,PluginIdentity.InternalName);
    var legacy=PluginIdentity.LegacyPresetDirectory(configDirectory+Path.DirectorySeparatorChar)!;
    Check(legacy==Path.Combine(importRoot,"Brio","PortraitLight","presets"),"legacy preset location is the sibling Brio folder");
    var current=Path.Combine(configDirectory,"presets");
    Check(PresetImport.CopyMissing(legacy,current)==default&&!Directory.Exists(current),"missing legacy folder is a no-op");
    Directory.CreateDirectory(legacy);Directory.CreateDirectory(current);
    var warm=JsonSerializer.Serialize(new Settings{Style=Style.Rembrandt});
    File.WriteAllText(Path.Combine(legacy,"warm.json"),warm);
    File.WriteAllText(Path.Combine(legacy,"kept.json"),warm);
    File.WriteAllText(Path.Combine(current,"kept.json"),"mine");
    File.WriteAllText(Path.Combine(legacy,"broken.json"),"{");
    File.WriteAllText(Path.Combine(legacy,"huge.json"),new string(' ',70000));
    File.SetAttributes(Path.Combine(legacy,"warm.json"),FileAttributes.ReadOnly);
    Check(PresetImport.CopyMissing(legacy,current)==new PresetImport.Result(1,1,2),"import copies valid, skips existing, rejects damaged and oversized presets");
    Check(File.ReadAllText(Path.Combine(current,"kept.json"))=="mine","import never overwrites a preset");
    Check(File.ReadAllText(Path.Combine(current,"warm.json"))==warm&&File.Exists(Path.Combine(legacy,"warm.json")),"import preserves preset bytes and the original");
    Check((File.GetAttributes(Path.Combine(current,"warm.json"))&FileAttributes.ReadOnly)==0,"imported preset stays editable");
    Check(PresetImport.CopyMissing(legacy,current)==new PresetImport.Result(0,2,2),"import is repeatable");
}
finally
{
    if(Directory.Exists(importRoot))
    {
        foreach(var file in Directory.GetFiles(importRoot,"*",SearchOption.AllDirectories)) File.SetAttributes(file,FileAttributes.Normal);
        Directory.Delete(importRoot,true);
    }
}
// Lamp aim: +Z points from the lamp to the target, +Y stays on the up side; degenerate input stays finite.
var aimRandom=new Random(7);
for(int i=0;i<500;i++)
{
    Vector3 R() => new((float)aimRandom.NextDouble()*4-2,(float)aimRandom.NextDouble()*4-2,(float)aimRandom.NextDouble()*4-2);
    var from=R(); var target=R(); var up=Vector3.Normalize(R()+new Vector3(0,.01f,0));
    if(Vector3.Distance(from,target)<.05f) continue;
    var q=LampAim.Toward(from,target,up);
    var dir=Vector3.Normalize(target-from);
    Check(Vector3.Distance(Vector3.Transform(Vector3.UnitZ,q),dir)<.001f,"lamp +Z points at the target");
    var side=Vector3.Cross(up,dir);
    if(side.LengthSquared()>.01f) Check(Vector3.Dot(Vector3.Transform(Vector3.UnitY,q),up)>=-.001f,"lamp +Y is not upside down");
    Check(MathF.Abs(q.Length()-1)<.001f,"lamp rotation is normalized");
}
Check(LampAim.Toward(Vector3.One,Vector3.One,Vector3.UnitY)==Quaternion.Identity,"lamp on the target keeps identity");
var straightDown=LampAim.Toward(new(0,3,0),Vector3.Zero,Vector3.UnitY);
Check(Vector3.Distance(Vector3.Transform(Vector3.UnitZ,straightDown),-Vector3.UnitY)<.001f&&float.IsFinite(straightDown.W),"lamp straight above aims down");
var keyAim=LampAim.Toward(new(1,1.6f,1),new(0,1.5f,0),Vector3.UnitY);
Check(Vector3.Transform(Vector3.UnitY,keyAim).Y>.9f,"a key light near head height stays upright");

// Light textures: game paths only, never disk paths; the bundled list parses completely.
Check(LightTextures.Normalize(@" BG\FFXIV\fst_f1\evt\f1e4\texture\F1E4_A.TEX ")=="bg/ffxiv/fst_f1/evt/f1e4/texture/f1e4_a.tex","texture path is trimmed, lower-cased and uses forward slashes");
Check(LightTextures.Normalize("|penumbra_1|bgcommon/texture/x.tex")=="bgcommon/texture/x.tex","resource prefix is stripped");
foreach(var bad in new[]{null,"","   ","C:/mods/x.tex",@"D:\mods\x.tex","/abs/x.tex","bg/../../x.tex","bg/x.png","x.tex","bg/x.tex\nbg/y.tex","|unterminated/x.tex",new string('a',300)+"/x.tex"})
    Check(LightTextures.Normalize(bad) is null,$"texture path refused: {bad?.Replace("\n","\\n")}");
var badCsv=new StringReader("path,name\nbg/a/x.tex,Good\nbg/a/y.tex,Two,Commas\nC:/disk/z.tex,Disk\n\nbg/a/w.tex, \nbg/a/v.tex,Also Good\n");
var parsedCsv=LightTextures.Parse(badCsv).ToList();
Check(parsedCsv.Count==2&&parsedCsv[0]==new LightTextureEntry("Good","bg/a/x.tex")&&parsedCsv[1].Name=="Also Good","texture list skips malformed rows");
Check(!LightTextures.Parse(new StringReader("just one column\nbg/a/x.tex,Name\n")).Any(),"texture list needs a two-column header");
var textureCsv=new DirectoryInfo(AppContext.BaseDirectory);
while(textureCsv is not null&&!File.Exists(Path.Combine(textureCsv.FullName,"research","Brio","Brio","Resources","Embedded","Data","LightTextures.csv"))) textureCsv=textureCsv.Parent;
Check(textureCsv is not null,"bundled texture list found");
using(var reader=new StreamReader(Path.Combine(textureCsv!.FullName,"research","Brio","Brio","Resources","Embedded","Data","LightTextures.csv")))
{
    var bundled=LightTextures.Parse(reader).ToList();
    Check(bundled.Count==88,"all 88 bundled light textures parse");
    Check(bundled.Select(x=>x.Path).Distinct().Count()==88,"bundled light texture paths are unique");
    Check(bundled.All(x=>x.Path.StartsWith("bg/")||x.Path.StartsWith("bgcommon/")),"bundled light textures are game paths");
}
// Pictures turned into light textures.
byte[] Pixels(int w,int h,Func<int,int,(byte r,byte g,byte b,byte a)> f) { var p=new byte[w*h*4]; for(int y=0;y<h;y++) for(int x=0;x<w;x++) { var c=f(x,y); int i=(y*w+x)*4; p[i]=c.r;p[i+1]=c.g;p[i+2]=c.b;p[i+3]=c.a; } return p; }
(byte b,byte g,byte r,byte a) Texel(byte[] tex,int size,int x,int y) { int i=LightTextureImage.HeaderSize+(y*size+x)*4; return (tex[i],tex[i+1],tex[i+2],tex[i+3]); }
uint U32(byte[] b,int o)=>BitConverter.ToUInt32(b,o); ushort U16(byte[] b,int o)=>BitConverter.ToUInt16(b,o);
foreach(var size in LightTextureImage.Sizes)
{
    var tex=LightTextureImage.Build(Pixels(3,3,(x,y)=>(255,255,255,255)),3,3,12,new(size));
    int mips=LightTextureImage.MipCount(size);
    Check(U32(tex,0)==0x00800000&&U32(tex,4)==0x1450,$"custom texture {size} is a 2D B8G8R8A8 texture");
    Check(U16(tex,8)==size&&U16(tex,10)==size&&U16(tex,12)==1&&tex[14]==mips&&tex[15]==0,$"custom texture {size} header size and mip count");
    Check(U32(tex,16)==0&&U32(tex,20)==1&&U32(tex,24)==2,$"custom texture {size} LOD table matches the game's");
    long expected=LightTextureImage.HeaderSize; uint offset=LightTextureImage.HeaderSize;
    for(int i=0,s=size;i<mips;i++,s=Math.Max(1,s>>1)) { Check(U32(tex,28+i*4)==offset,$"custom texture {size} mip {i} offset"); offset+=(uint)(s*s*4); expected+=s*s*4; }
    for(int i=mips;i<13;i++) Check(U32(tex,28+i*4)==0,$"custom texture {size} unused surface {i} is empty");
    Check(tex.Length==expected,$"custom texture {size} file length");
    Check(Texel(tex,size,size/2,size/2)==(255,255,255,255),$"custom texture {size} centre is white");
    foreach(var (x,y) in new[]{(0,0),(size-1,0),(0,size-1),(size-1,size-1),(size/2,0),(0,size/2),(size-1,size/2),(size/2,size-1)})
        Check(Texel(tex,size,x,y)==(0,0,0,255),$"custom texture {size} edge ({x},{y}) is black");
    int last=(int)U32(tex,28+(mips-1)*4); Check(tex[last+3]==255&&tex[last]>200,$"custom texture {size} smallest mip keeps the average");
}
Check(LightTextureImage.MipCount(256)==9&&LightTextureImage.MipCount(512)==10&&LightTextureImage.MipCount(1024)==11,"mip counts match the game's light textures");
{
    var clear=LightTextureImage.Build(Pixels(2,2,(x,y)=>(255,255,255,0)),2,2,8,new(256));
    Check(Texel(clear,256,128,128)==(0,0,0,255),"transparent parts block the light");
    var inverted=LightTextureImage.Build(Pixels(2,2,(x,y)=>(255,255,255,0)),2,2,8,new(256,Invert:true));
    Check(Texel(inverted,256,128,128)==(255,255,255,255)&&Texel(inverted,256,0,128)==(0,0,0,255),"invert turns black to white but keeps the frame black");
    var red=LightTextureImage.Build(Pixels(2,2,(x,y)=>(255,0,0,255)),2,2,8,new(256));
    Check(Texel(red,256,128,128)==(0,0,255,255),"colour is kept and written as BGRA");
    var grey=LightTextureImage.Build(Pixels(2,2,(x,y)=>(255,0,0,255)),2,2,8,new(256,Grayscale:true));
    var g=Texel(grey,256,128,128); Check(g.r==g.g&&g.g==g.b&&g.r==54,"black and white uses luminance");
    var wide=LightTextureImage.Build(Pixels(8,2,(x,y)=>(255,255,255,255)),8,2,32,new(256));
    Check(Texel(wide,256,128,128).r==255&&Texel(wide,256,128,60).r==0&&Texel(wide,256,128,200).r==0&&Texel(wide,256,2,128).r==255,"keep proportions adds black bars above and below");
    var stretched=LightTextureImage.Build(Pixels(8,2,(x,y)=>(255,255,255,255)),8,2,32,new(256,KeepProportions:false));
    Check(Texel(stretched,256,128,2).r==255&&Texel(stretched,256,128,253).r==255,"stretch fills the square inside the frame");
    var tall=LightTextureImage.Fit(100,400,512,true); Check(tall.Y==1&&tall.Height==510&&tall.Width is 127 or 128&&tall.X==1+(510-tall.Width)/2,"tall picture fits by height");
    var padded=new byte[4*16]; for(int y=0;y<4;y++) for(int x=0;x<2;x++) { int i=y*16+x*4; padded[i]=padded[i+1]=padded[i+2]=padded[i+3]=255; }
    Check(Texel(LightTextureImage.Build(padded,2,4,16,new(256)),256,128,128).r==255,"row pitch wider than the picture is honoured");
    var rnd=new Random(7); var noise=Pixels(300,200,(x,y)=>((byte)rnd.Next(256),(byte)rnd.Next(256),(byte)rnd.Next(256),255));
    double mean=0; for(int i=0;i<noise.Length;i+=4) mean+=noise[i]; mean/=300*200;
    var small=LightTextureImage.Build(noise,300,200,1200,new(256,KeepProportions:false)); double outMean=0; int n=0;
    for(int y=1;y<255;y++) for(int x=1;x<255;x++) { outMean+=Texel(small,256,x,y).r; n++; }
    Check(Math.Abs(outMean/n-mean)<1.5,"shrinking keeps the average brightness");
    var stripes=LightTextureImage.Build(Pixels(2,1,(x,y)=>x==0?((byte)0,(byte)0,(byte)0,(byte)255):((byte)255,(byte)255,(byte)255,(byte)255)),2,1,8,new(256,KeepProportions:false));
    Check(Texel(stripes,256,20,128).r<10&&Texel(stripes,256,235,128).r>245&&Texel(stripes,256,127,128).r is >60 and <195,"enlarging blends smoothly");
    foreach(var bad in new Action[]{
        ()=>LightTextureImage.Build(new byte[16],2,2,8,new(300)),
        ()=>LightTextureImage.Build(new byte[16],0,2,8,new(256)),
        ()=>LightTextureImage.Build(new byte[16],2,2,4,new(256)),
        ()=>LightTextureImage.Build(new byte[15],2,2,8,new(256)),
        ()=>LightTextureImage.Build(new byte[16],8193,1,8193*4,new(256))})
    { bool threw=false; try { bad(); } catch(ArgumentException) { threw=true; } Check(threw,"bad picture input is refused"); }
    var white=LightTextureImage.Build(Pixels(3,3,(x,y)=>(255,255,255,255)),3,3,12,new(256));
    var path=LightTextureImage.GamePathFor(white);
    Check(LightTextureImage.IsCustomGamePath(path)&&LightTextures.Normalize(path)==path,"custom path is a valid light texture path");
    Check(path==LightTextureImage.GamePathFor(LightTextureImage.Build(Pixels(3,3,(x,y)=>(255,255,255,255)),3,3,12,new(256))),"same picture gives the same path");
    Check(path!=LightTextureImage.GamePathFor(red),"a different picture gives a different path");
    var file=LightTextureImage.FileNameFor(path); Check(file is not null&&!file.Contains('/')&&LightTextureImage.GamePathForFile(file)==path,"custom path maps to one plain file name and back");
    foreach(var badPath in new string?[]{null,"","bgcommon/portraitlight/light_0123456789ABCDEF.tex","bgcommon/portraitlight/light_0123456789abcde.tex","bgcommon/portraitlight/sub/light_0123456789abcdef.tex","bgcommon/portraitlight/light_0123456789abcdef.tex/../x.tex","bg/portraitlight/light_0123456789abcdef.tex"})
        Check(!LightTextureImage.IsCustomGamePath(badPath)&&LightTextureImage.FileNameFor(badPath) is null,$"not a custom path: {badPath}");
    foreach(var badFile in new string?[]{null,"../light_0123456789abcdef.tex","light_0123456789abcdef.tex.png","x/light_0123456789abcdef.tex","LIGHT_0123456789ABCDEF.TEX"})
        Check(LightTextureImage.GamePathForFile(badFile) is null,$"not a custom file: {badFile}");
    Check(LightTextureImage.DisplayName("pictures/My Logo.png")=="My Logo"&&LightTextureImage.DisplayName(null)=="Custom image"&&LightTextureImage.DisplayName("a\tb|c.png")=="a b c"&&LightTextureImage.DisplayName(new string('x',60)+".png").Length==40,"custom texture names are short and clean");
    Check(LightTextureImage.IsSupportedImage("x.PNG")&&LightTextureImage.IsSupportedImage("x.jpeg")&&!LightTextureImage.IsSupportedImage("x.tex")&&!LightTextureImage.IsSupportedImage("x"),"supported picture types");
    // Grayscale PNGs decode to R8_UNORM; their RGBA copy is red only and must come back as gray, not a red light.
    {
        int gw=3,gh=2,gp=16; var redOnly=new byte[gp*gh];
        for(int y=0;y<gh;y++)for(int x=0;x<gw;x++){redOnly[y*gp+x*4]=(byte)(40*(y*gw+x)+10);redOnly[y*gp+x*4+3]=255;}
        redOnly[12]=99; // padding bytes past the row are ignored
        Check(LightTextureImage.MayBeSingleChannel(redOnly,gw,gh,gp),"red-only pixels are flagged as a possible single-channel picture");
        Check(LightTextureImage.SingleChannelKindForDxgi(61)==SingleChannelSource.Red&&LightTextureImage.SingleChannelKindForDxgi(56)==SingleChannelSource.Red&&LightTextureImage.SingleChannelKindForDxgi(41)==SingleChannelSource.Red,"R8, R16 and R32 float pictures are single-channel redOnly");
        Check(LightTextureImage.SingleChannelKindForDxgi(65)==SingleChannelSource.Alpha,"A8 pictures are alpha only");
        Check(LightTextureImage.SingleChannelKindForDxgi(28)==SingleChannelSource.None&&LightTextureImage.SingleChannelKindForDxgi(87)==SingleChannelSource.None&&LightTextureImage.SingleChannelKindForDxgi(0)==SingleChannelSource.None,"colour pictures are left alone");
        LightTextureImage.ExpandSingleChannel(redOnly,gw,gh,gp,SingleChannelSource.Red);
        bool gray=true; for(int y=0;y<gh;y++)for(int x=0;x<gw;x++){int i=y*gp+x*4; byte v=(byte)(40*(y*gw+x)+10); gray&=redOnly[i]==v&&redOnly[i+1]==v&&redOnly[i+2]==v&&redOnly[i+3]==255;}
        Check(gray,"a red-only picture becomes the same gray in every channel");
        Check(redOnly[12]==99,"row padding is not touched");
        Check(!LightTextureImage.MayBeSingleChannel(redOnly,gw,gh,gp),"after expansion the picture no longer looks single-channel");
        var alpha=new byte[]{0,0,0,0, 0,0,0,128, 0,0,0,255};
        LightTextureImage.ExpandSingleChannel(alpha,3,1,12,SingleChannelSource.Alpha);
        Check(alpha[0]==0&&alpha[3]==255&&alpha[4]==128&&alpha[6]==128&&alpha[8]==255&&alpha[11]==255,"an alpha-only picture uses its alpha as gray and becomes opaque");
        var colour=new byte[]{200,0,0,255, 0,1,0,255};
        Check(!LightTextureImage.MayBeSingleChannel(colour,2,1,8),"any green or blue means a normal colour picture");
        var untouched=(byte[])colour.Clone(); LightTextureImage.ExpandSingleChannel(untouched,2,1,8,SingleChannelSource.None);
        Check(untouched.AsSpan().SequenceEqual(colour),"no conversion when the format is not single-channel");
        Check(!LightTextureImage.MayBeSingleChannel(new byte[4],2,1,8),"too-short buffers are not flagged");
        // The gray picture then builds a neutral texture: every channel equal on the top mip.
        var g8=new byte[16*16*4]; for(int i=0;i<16*16;i++){g8[i*4]=(byte)(i%256);g8[i*4+3]=255;}
        LightTextureImage.ExpandSingleChannel(g8,16,16,64,SingleChannelSource.Red);
        var gtex=LightTextureImage.Build(g8,16,16,64,new LightTextureImageOptions(256,KeepProportions:false));
        bool neutral=true; for(int i=80;i<80+256*256*4;i+=4) neutral&=gtex[i]==gtex[i+1]&&gtex[i+1]==gtex[i+2];
        Check(neutral,"a grayscale picture gives a neutral (not redOnly) light texture");

        // The tab indexes these by Style, so a new style needs both.
        Check(Lighting.StyleNames.Length==Enum.GetValues<Style>().Length,"every style has a name");
        Check(Lighting.Descriptions.Length==Enum.GetValues<Style>().Length,"every style has a description");
        Check(Lighting.StyleNames.Distinct().Count()==Lighting.StyleNames.Length && Lighting.StyleNames.All(x=>!string.IsNullOrWhiteSpace(x)),"style names are distinct");

        // Brio's sections wrap into more columns as the window gets wider.
        Check(ColumnFlow.Count(319,320,16,6)==1 && ColumnFlow.Count(655,320,16,6)==1 && ColumnFlow.Count(656,320,16,6)==2 && ColumnFlow.Count(992,320,16,6)==3,"a column is added once it fits");
        Check(ColumnFlow.Count(99999,320,16,6)==6 && ColumnFlow.Count(-5,320,16,6)==1 && ColumnFlow.Count(float.NaN,320,16,6)==1 && ColumnFlow.Count(900,0,16,6)==1,"the column count stays in its limits");
        Check(ColumnFlow.Place(400,[190,25,230,60],1).SequenceEqual([0,0,0,0]),"one column keeps everything");
        Check(ColumnFlow.Place(400,[190,25,230,60],2).SequenceEqual([1,1,1,0]),"sections fill the space beside the list, then below it");
        Check(ColumnFlow.Place(400,[190,25,230,60],3).SequenceEqual([1,2,2,1]),"each section takes the shortest column");
        Check(ColumnFlow.Place(0,[0,0,0],3).SequenceEqual([0,1,2]) && ColumnFlow.Place(0,[],3).Length==0,"sections of unknown height still spread out");
        Check(ColumnFlow.InOrder([100,100,100,100],2).SequenceEqual([0,0,1,1]) && ColumnFlow.InOrder([300,50,50,50,50,50,50],2).SequenceEqual([0,1,1,1,1,1,1]),"in order, sections split where the tallest column is shortest");
        Check(ColumnFlow.InOrder([10,20,30],1).SequenceEqual([0,0,0]) && ColumnFlow.InOrder([10,20],5).SequenceEqual([0,1]) && ColumnFlow.InOrder([],3).Length==0,"in order, the column count stays in its limits");
        Check(ColumnFlow.InOrder([0,0,0],2).SequenceEqual([0,0,1]) && ColumnFlow.InOrder([50,50,50,50,50,50],3).SequenceEqual([0,0,1,1,2,2]),"in order, a tie keeps more in the earlier columns");
        {
            var order=ColumnFlow.InOrder([120,260,240,300,200,110,90,150,330,420,280,40],3);
            Check(order.Zip(order.Skip(1)).All(p=>p.Second==p.First||p.Second==p.First+1) && order[0]==0 && order[^1]==2,"in order, each column follows the one before");
        }

        // Effects of spells: length, detaching from bones, and which files an action uses.
        static byte[] Blk(string tag, params byte[][] inner) { var body=inner.SelectMany(x=>x).ToArray(); var t=System.Text.Encoding.ASCII.GetBytes(tag); Array.Reverse(t); return [..t,..BitConverter.GetBytes(body.Length),..body,..new byte[(4-body.Length%4)%4]]; }
        static byte[] Num(string tag,int v)=>Blk(tag,BitConverter.GetBytes(v));
        static byte[] Part(int from,int to,int bone)=>[..Num("StTm",from),..Num("EdTm",to),..Num("BdNo",bone)];
        byte[] Effect(int lastEnd)=>Blk("AVFX",Num("Ver1",7),Blk("Odd1",[1,2,3]),Blk("TmLn",Num("LpSt",0),Num("BnNo",0),Blk("Item",Part(0,30,2)),Blk("Item",Part(0,30,2),Part(9,lastEnd,-1),Part(5,60,0))),Blk("Emit",Num("BdNo",4)));
        var fx=Effect(120); var before=fx.ToArray();
        Check(EffectFile.Length(fx)==4f,"an effect lasts until its last part ends");
        Check(EffectFile.Length(Effect(-1))==0,"an effect that runs on has no length");
        Check(EffectFile.Unbind(fx)==4 && EffectFile.Unbind(fx)==0,"the timeline and every attached part are detached, not only the first of a block");
        Check(fx.Length==before.Length && fx.Zip(before).Count(z=>z.First!=z.Second)==16 && EffectFile.Length(fx)==4f && fx[^4]==4,"detaching changes nothing else");
        bool safe=true; for(int cut=0;cut<before.Length;cut++) { var part=before[..cut]; EffectFile.Unbind(part); safe&=float.IsFinite(EffectFile.Length(part)); }
        var fuzz=new Random(5); for(int i=0;i<3000;i++) { var bad=before.ToArray(); for(int k=0;k<4;k++) bad[fuzz.Next(bad.Length)]=(byte)fuzz.Next(256); EffectFile.Unbind(bad); safe&=EffectFile.Length(bad)>=0; }
        Check(safe && EffectFile.Length([])==0,"damaged effect files are read safely");
        Check(EffectFile.IsCharacterEffect("vfx/action/a.avfx") && EffectFile.IsCharacterEffect("chara/monster/m1/a.avfx") && !EffectFile.IsCharacterEffect("bgcommon/vfx/eff/w.avfx"),"scenery effects are left alone");
        var tmb="TMLB\0\u0001vfx/action/x/eff/x_1.avfx\0\0vfx/action/x/eff/x_1.avfx\0.avfx\0sound/a.scd\0vfx/common/eff/y.avfx"u8;
        Check(ActionEffects.InTimeline(tmb).Select(e=>e.Path).SequenceEqual(["vfx/action/x/eff/x_1.avfx","vfx/common/eff/y.avfx"]) && ActionEffects.InTimeline([]).Length==0,"effects are found in an action's timeline");
        // A timeline with an effect at frame 24, a number at frame 33 and another effect at frame 9.
        static byte[] Ent(string kind,short frame,params int[] fields)=>[..System.Text.Encoding.ASCII.GetBytes(kind),..BitConverter.GetBytes(12+fields.Length*4),1,0,..BitConverter.GetBytes(frame),..fields.SelectMany(BitConverter.GetBytes)];
        byte[] timed=[..new byte[12],..Ent("TMAC",5),..Ent("C012",24,30,0,52),..Ent("C011",33,1),..Ent("C173",9,0,21),.."a/b.avfx\0c.avfx\0"u8];
        Check(timed.Length==12+12+24+16+20+16 && ActionEffects.InTimeline(timed).SequenceEqual([new("a/b.avfx",.8f),new("c.avfx",.3f)]) && ActionEffects.HitTime(timed)==1.1f && ActionEffects.HitTime([])==0,"each effect starts at its own frame");
        bool calm=true; for(int i=0;i<3000;i++) { var bad=timed.ToArray(); for(int k=0;k<3;k++) bad[fuzz.Next(bad.Length)]=(byte)fuzz.Next(256); calm&=ActionEffects.InTimeline(bad).All(e=>e.Start>=0) && ActionEffects.HitTime(bad)>=0; } Check(calm,"damaged timelines are read safely");
        var made=ActionEffects.Parts([new("vfx/common/eff/c.avfx",0),new("",0)],[new("vfx/common/eff/s.avfx",.5f),new("vfx/action/a.avfx",.3f)],[new("vfx/action/h.avfx",.7f),new("vfx/action/a.avfx",0)]);
        Check(new ActionEffect("A",1,"",true,made).Whole=="vfx/action/a.avfx;vfx/common/eff/s.avfx@0.2;vfx/action/h.avfx@0.4" && new ActionEffect("A",1,"",true,made[2..]).Whole is null,"a whole action is its effects without the casting, in order");
        Check(EffectGroup.Write(EffectGroup.Read("b.avfx@1.25;a.avfx@0.25"))=="a.avfx;b.avfx@1" && EffectGroup.Read("x.avfx").Single()==new TimedEffect("x.avfx",0) && EffectGroup.Read("").Length==0 && EffectGroup.Read(null).Length==0 && EffectGroup.Read("a.avfx;A.avfx@3;b.avfx@NaN;c@d.avfx").Length==3,"groups of effects survive being written and read");
        Check(EffectGroup.Read(string.Join(';',Enumerable.Range(0,90).Select(i=>$"{i}.avfx"))).Length==EffectGroup.MaxEffects,"a group has a sensible size");
        // The game's loaded copy: a block holding the header, two timelines and their parts.
        {
            const int size=0x400; var mem=System.Runtime.InteropServices.Marshal.AllocHGlobal(size+64);
            void Build() { for(int i=0;i<size+64;i++) System.Runtime.InteropServices.Marshal.WriteByte(mem,i,(byte)(i<size?0x11:0x77)); L(0,mem); I(8,size); L(0x30,mem+0x108); B(0xE8,2); L(0x100,2);
                B(0x108,3); B(0x110,0); L(0x118,mem+0x200); B(0x128,1); B(0x130,0xFF); L(0x138,mem+0x300); B(0x200+3,0); B(0x200+0x2A+3,0xFF); B(0x200+0x54+3,4); B(0x300+3,0xFF); }
            void L(int at,nint v)=>System.Runtime.InteropServices.Marshal.WriteIntPtr(mem,at,v); void I(int at,int v)=>System.Runtime.InteropServices.Marshal.WriteInt32(mem,at,v); void B(int at,int v)=>System.Runtime.InteropServices.Marshal.WriteByte(mem,at,(byte)v);
            byte[] Copy() { var b=new byte[size+64]; System.Runtime.InteropServices.Marshal.Copy(mem,b,0,b.Length); return b; }
            Build(); var was=Copy(); int loose=LoadedEffect.Detach(mem); var now=Copy();
            Check(loose==3 && LoadedEffect.Detach(mem)==0 && now.Select((v,i)=>(v,i)).Where(z=>z.v!=was[z.i]).Select(z=>z.i).SequenceEqual([0x110,0x203,0x257]),"a loaded effect loses its timeline and part links and nothing else");
            bool Refused(Action change) { Build(); change(); var a=Copy(); return LoadedEffect.Detach(mem)==-1 && Copy().SequenceEqual(a); }
            Check(LoadedEffect.Detach(0)==-1 && Refused(()=>L(0x100,3)) && Refused(()=>L(0x30,mem+size-8)) && Refused(()=>L(0x30,0)) && Refused(()=>L(0x138,mem+size-10)) && Refused(()=>L(0x118,mem-0x80)) && Refused(()=>I(8,16)) && Refused(()=>L(0,0)) && Refused(()=>L(0,mem+0x40)) && Refused(()=>B(0xE8,200)),"a loaded effect that looks different is left alone");
            Build(); B(0xE8,0); Check(LoadedEffect.Detach(mem)==0,"a loaded effect without timelines is fine");
            System.Runtime.InteropServices.Marshal.FreeHGlobal(mem);
        }
        var cycle=new EffectCycle([0,.2f,1]); cycle.Restart();
        Check(cycle.Advance(0).SequenceEqual([0]) && cycle.Advance(.1f).Count==0 && cycle.Advance(.15f).SequenceEqual([1]) && !cycle.HasStarted(2) && cycle.Advance(float.NaN).Count==0 && cycle.Advance(5).SequenceEqual([2]) && cycle.Advance(5).Count==0,"each effect of a group starts once, in turn");
        cycle.Restart(); Check(cycle.Time==0 && cycle.Advance(0).SequenceEqual([0]) && !cycle.HasStarted(1),"a group starts over together");
        Check(made.Select(p=>p.Label).SequenceEqual(["Effect 1","Effect 2","Target","Casting"]) && made[0].Path=="vfx/action/a.avfx","an action's own effect comes first, without repeats");
        ActionEffect Act(string n,string j,bool player,params string[] paths)=>new(n,1,j,player,[..paths.Select(p=>new EffectPart("Effect",p))]);
        var tidy=ActionEffects.Tidy([Act("Rapture","",false,"a"),Act("Asylum","WHM",true,"b"),Act("Rapture","CNJ WHM",true,"a"),Act("Rapture","",false,"z"),Act("Empty","WHM",true),Act("Asylum (PvP)","WHM",true,"b"),Act("\u25CFDraft (PvP)","WHM",true,"n")]);
        Check(tidy.Length==3 && tidy[0].Name=="Asylum" && tidy[1].IsPlayer && tidy[1].IsFor("whm") && !tidy[1].IsFor("WH") && tidy[1].Matches("rapt") && !tidy[1].Matches("q"),"copies of an action are folded into the player's");

        // Hiding a light must keep the game's "registered for culling" mark (0x04), or the light is registered twice.
        // This models the game: an update registers a light whose mark is missing; destroying it frees one entry.
        static int Leaked(Func<byte,bool,byte> set) {
            byte flags=LightVisibility.Shown; int entries=0;
            void Update() { if((flags&LightVisibility.Registered)==0) {flags|=LightVisibility.Registered;entries++;} }
            Update(); foreach(var show in new[]{false,false,true,false,true,true}) {flags=set(flags,show);Update();}
            return entries-1;
        }
        Check(Leaked(LightVisibility.Set)==0,"hiding and showing a light never registers it twice");
        Check(Leaked((_,show)=>(byte)(show?79:0))>0,"the check catches the old way of hiding a light");
        bool shown=true,unseen=true; for(int f=0;f<256;f++) { shown&=LightVisibility.IsVisible(LightVisibility.Set((byte)f,true)); unseen&=!LightVisibility.IsVisible(LightVisibility.Set((byte)f,false)); }
        Check(shown && unseen,"a light reads as shown or hidden from any state");
        Check(LightVisibility.Set(79,true)==79 && LightVisibility.Set(79,false)==4 && LightVisibility.Set(0x4B,true)==0x4B,"visibility values match the game's");

        // Pattern size and reach of a textured spot light.
        Check(MathF.Abs(LightPattern.SizeFor(128,26)-2*MathF.Tan(38.5f*MathF.PI/180))<1e-4f,"a pattern spans half the cone");
        Check(LightPattern.SizeFor(180,180)==LightPattern.MaxSize && LightPattern.SizeFor(170,5)==LightPattern.MaxSize,"the game's cone limit caps the size");
        bool round=true,legal=true,kept=true;
        foreach(var smooth in new[]{0f,.5f,26f,90f,175f}) for(float size=LightPattern.MinSize;size<=LightPattern.MaxSize;size+=.05f) {
            var (a,s)=LightPattern.ForSize(size,smooth);
            round&=MathF.Abs(LightPattern.SizeFor(a,s)-size)<1e-3f; legal&=a is >=0 and <=170.001f && s>=0 && a+s<=175.001f;
            if(size>1 && size<1.7f && smooth is >5 and <=26) kept&=MathF.Abs(s-smooth)<1e-3f;
        }
        Check(round,"setting a pattern size gives that size"); Check(legal,"a pattern size never leaves the game's limits"); Check(kept,"smoothing is kept when it fits");
        Check(float.IsFinite(LightPattern.ForSize(float.NaN,float.NaN).Angle),"bad pattern sizes are refused");
        var turn=Quaternion.CreateFromYawPitchRoll(.7f,.4f,0); var rays=LightPattern.Rays(turn,90,10).ToArray();
        Check(rays.Length==81 && rays.All(r=>MathF.Abs(r.Length()-1)<1e-4f),"rays cover a 9 by 9 grid");
        Check(Vector3.Distance(rays[40],Vector3.Transform(Vector3.UnitZ,turn))<1e-4f,"the middle ray follows the beam");
        // A lamp 5 up, tilted down at the floor: the range must reach the far edge of the pattern.
        var tilt=LampAim.Toward(new(0,5,0),new(0,0,6),Vector3.UnitY);
        var hits=LightPattern.Rays(tilt,60,10).Where(r=>r.Y<0).Select(r=>5/-r.Y).ToArray();
        Check(LightPattern.RangeFor(hits) is { } reach && reach>=Math.Min(LightPattern.MaxReach,hits.Max()) && hits.Length==81,"the range reaches the whole pattern");
        Check(LightPattern.RangeFor([]) is null && LightPattern.RangeFor([float.NaN,float.PositiveInfinity]) is null && LightPattern.RangeFor([500])==LightPattern.MaxReach,"no hits leave the range alone and far hits are capped");
    }
}
{ // Lens effects on pictures
    Check(LensEffects.Kinds.Select(x=>x.Effect).Distinct().Count()==Enum.GetValues<LensEffect>().Length && LensEffects.Kinds.Select(x=>x.Name).Distinct().Count()==LensEffects.Kinds.Length && LensEffects.Kinds[0].Effect==LensEffect.None,"every lens effect is listed once, with none first");
    var wet=new[]{LensEffect.RainLens,LensEffect.RainWindow,LensEffect.Drizzle,LensEffect.Steam};
    for(int k=1;k<LensEffects.Kinds.Length;k++) foreach(var (w,h) in new[]{(1280,720),(720,1280),(64,48),(1,1)})
    {
        var kind=LensEffects.Kinds[k]; string what=$"{kind.Name} {w}x{h}";
        var s=new BorderSettings(); s.ChooseEffect(k);
        Check(s.Effect==kind.Effect && (kind.Color is null || s.EffectColor==kind.Color),what+": choosing it sets the effect and its color");
        var img=LensEffects.Overlay(w,h,s); Check(img.Length==w*h*4,what+": has the picture's size");
        var lay=LensEffects.Layout(w,h,s);
        Check(wet.Contains(kind.Effect)==(lay.Drops.Length>0) || w<100,what+": only wet glass has drops");
        Check(lay.Drops.All(d=>d.Center.X>=0 && d.Center.X<=w && d.Center.Y>=0 && d.Center.Y<=h*1.02f && d.Radius.X>0 && d.Radius.Y>0 && float.IsFinite(d.Bend)),what+": drops lie on the picture");
        Check(lay.Drops.Length<=LensEffects.MaxDrops,what+": the number of drops is capped");
        if(w<1000) continue;
        long inked=0; for(int i=3;i<img.Length;i+=4) inked+=img[i]; Check(inked>0,what+": it draws something");
        Check(img.AsSpan().SequenceEqual(LensEffects.Overlay(w,h,s)),what+": the same settings draw the same picture");
        var t=s.Copy(); t.Pattern++; Check(!s.Same(t),what+": another layout changes the settings");
        if(kind.Effect!=LensEffect.Grain) Check(!img.AsSpan().SequenceEqual(LensEffects.Overlay(w,h,t)),what+": another layout looks different");
        long Ink(float amount){var a=s.Copy();a.Amount=amount;var o=LensEffects.Overlay(w,h,a);long n=0;for(int i=3;i<o.Length;i+=4)n+=o[i];return n;}
        Check(Ink(BorderSettings.MinAmount)<Ink(BorderSettings.MaxAmount),what+": more of it covers more");
        if(kind.Effect is LensEffect.RainLens or LensEffect.RainWindow or LensEffect.Drizzle) { bool apart=true; var ds=lay.Drops; for(int i=0;i<ds.Length && apart;i++) for(int j=i+1;j<ds.Length;j++) if(Vector2.Distance(ds[i].Center,ds[j].Center)<Math.Min(ds[i].Radius.X,ds[j].Radius.X)) { apart=false; break; } Check(apart,what+": drops do not lie on each other"); }
    }
    { var s=new BorderSettings(); Check(LensEffects.Layout(640,480,s).Drops.Length==0 && LensEffects.Overlay(640,480,s).All(b=>b==0),"no effect draws nothing");
      Check(PictureBorders.Overlay(640,480,s).AsSpan().SequenceEqual(PictureBorders.Render(640,480,s)),"without an effect the overlay is the border alone");
      Check(!s.Changes,"nothing chosen changes nothing"); s.ChooseEffect(LensEffects.IndexOf(LensEffect.Frost)); Check(s.Changes,"an effect alone changes the picture");
      var e=new BorderSettings(); Check(!s.Same(e),"choosing an effect changes the settings"); e=s.Copy(); e.Amount=2; Check(!s.Same(e),"the amount changes the settings"); e=s.Copy(); e.EffectSize=2; Check(!s.Same(e),"the size changes the settings"); e=s.Copy(); e.EffectColor=1; Check(!s.Same(e),"the effect color changes the settings");
      e=s.Copy(); e.Amount=float.NaN; e.EffectSize=99; var o=LensEffects.Overlay(320,200,e); Check(o.Length==320*200*4,"amounts and sizes out of range are kept in range"); }
    // A drop shows the scene upside down and leaves the rest alone.
    { var d=new LensDrop(new(100,100),new(20,20),-2); Check(LensEffects.Sample(d,new(300,50))==new Vector2(300,50) && LensEffects.Sample(d,new(100,120.5f))==new Vector2(100,120.5f),"a point outside a drop is its own");
      Check(LensEffects.Sample(d,new(100,90)).Y>100 && LensEffects.Sample(d,new(110,100)).X<100,"a drop turns the scene upside down");
      Check(Vector2.Distance(LensEffects.Sample(d,new(100,100)),new(100,100))<1e-3f,"the middle of a drop shows what is behind it"); }
    // On an even color, bending changes nothing, so the saved picture is just the overlay on top: the same as the preview.
    foreach(var fx in new[]{LensEffect.RainLens,LensEffect.RainWindow,LensEffect.Steam,LensEffect.Frost,LensEffect.Bokeh})
    { var s=new BorderSettings(); s.ChooseEffect(LensEffects.IndexOf(fx)); s.Choose(PictureBorders.IndexOf(BorderStyle.Frame)); int w=1200,h=800; var flat=new byte[w*h*4]; for(int i=0;i<flat.Length;i+=4){flat[i]=40;flat[i+1]=120;flat[i+2]=200;flat[i+3]=255;}
      var (made,mw,mh)=PictureBorders.Frame(flat,w,h,w*4,s); var over=PictureBorders.Overlay(w,h,s); bool same=mw==w&&mh==h;
      for(int i=0;i<made.Length && same;i+=4) { float a=over[i+3]/255f; for(int c=0;c<3;c++) same&=Math.Abs(made[i+c]-(over[i+c]*a+flat[i+c]*(1-a)))<=2; } Check(same,LensEffects.Kinds[LensEffects.IndexOf(fx)].Name+": the saved picture is the preview over the picture"); }
    // On a gradient the drops really bend the picture, and nothing outside them moves.
    { var s=new BorderSettings(); s.ChooseEffect(LensEffects.IndexOf(LensEffect.RainLens)); int w=900,h=600; var pic=new byte[w*h*4]; for(int y=0;y<h;y++) for(int x=0;x<w;x++){int i=(y*w+x)*4;pic[i]=(byte)(x*255/w);pic[i+1]=(byte)(y*255/h);pic[i+2]=128;pic[i+3]=255;}
      var copy=(byte[])pic.Clone(); LensEffects.Apply(copy,w,h,s); var lay=LensEffects.Layout(w,h,s); var over=LensEffects.Overlay(w,h,s); int moved=0; bool still=true;
      for(int y=0;y<h;y++) for(int x=0;x<w;x++){int i=(y*w+x)*4; bool inside=lay.Drops.Any(d=>((new Vector2(x+.5f,y+.5f)-d.Center)/d.Radius).Length()<1.05f); if(inside){ if(over[i+3]<40 && Math.Abs(copy[i+1]-pic[i+1])>20) moved++; } else still&=copy[i]==pic[i]&&copy[i+1]==pic[i+1]; }
      Check(moved>100,"drops bend the scene behind them"); Check(still,"outside the drops the picture is untouched"); }
    // A shape cut keeps the effect inside the cut.
    { var s=new BorderSettings{Shape=PictureShape.Square}; s.ChooseEffect(LensEffects.IndexOf(LensEffect.Snow)); int w=1600,h=900; var pic=new byte[w*h*4]; var (made,mw,mh)=PictureBorders.Frame(pic,w,h,w*4,s); Check(mw==900&&mh==900,"an effect does not change the shape");
      var flat=new byte[900*900*4]; for(int i=3;i<flat.Length;i+=4) flat[i]=255; LensEffects.Apply(flat,900,900,s); Check(made.AsSpan().SequenceEqual(flat),"the effect is laid out on the cut picture"); }
    { var s=new BorderSettings(); s.ChooseEffect(LensEffects.IndexOf(LensEffect.Drizzle)); s.Amount=BorderSettings.MaxAmount; s.EffectSize=BorderSettings.MinEffectSize; var sw=System.Diagnostics.Stopwatch.StartNew(); var big=new byte[3840*2160*4]; LensEffects.Apply(big,3840,2160,s); Check(sw.Elapsed.TotalSeconds<15,"a 4K picture with the most drops is done in time"); }
    { var bad=new BorderSettings(); bad.ChooseEffect(1); Check(Refuses(()=>LensEffects.Apply(new byte[10],10,10,bad)),"a picture of the wrong size is refused"); }
    static bool Refuses(Action a) { try { a(); return false; } catch(ArgumentException) { return true; } }
}
{ // Camera angles and matching a picture (rc34)
    const float D=CameraShots.Degree; float aspect=16/9f;
    Check(CameraShots.Kinds.Select(x=>x.Angle).Distinct().Count()==Enum.GetValues<CameraAngle>().Length && CameraShots.Kinds.Select(x=>x.Name).Distinct().Count()==CameraShots.Kinds.Length,"every camera angle is listed once");
    // Aiming and the view Brio's free camera builds.
    { var rnd=new Random(7); bool back=true;
      for(int i=0;i<500;i++){ var f=Vector3.Normalize(new(rnd.NextSingle()*2-1,(rnd.NextSingle()*2-1)*.9f,rnd.NextSingle()*2-1)); if(MathF.Abs(MathF.Asin(f.Y))>CameraShots.MaxPitch) continue; var p=CameraShots.Aim(new(1,2,3),f,0,1); back&=Vector3.Distance(p.Forward,f)<1e-3f; }
      Check(back,"a camera aimed a way looks that way");
      var ahead=CameraShots.Aim(Vector3.Zero,Vector3.UnitZ,0,60*D);
      Check(Vector2.Distance(CameraShots.Project(ahead,new(0,0,5),aspect)!.Value,new(.5f,.5f))<1e-4f,"a point straight ahead is in the middle");
      Check(CameraShots.Project(ahead,new(0,1,5),aspect)!.Value.Y<.5f && CameraShots.Project(ahead,new(-1,0,5),aspect)!.Value.X>.5f,"up is up and right is right (looking along +Z, right is -X)");
      Check(CameraShots.Project(ahead,new(0,0,-5),aspect) is null,"a point behind the camera is not on the screen");
      var top=CameraShots.Project(ahead,new(0,5*MathF.Tan(30*D),5),aspect)!.Value; Check(MathF.Abs(top.Y)<1e-3f,"the field of view is the screen's height");
      var rolled=ahead with {Roll=20*D}; var a=CameraShots.Project(rolled,new(0,1,5),aspect)!.Value; var b=CameraShots.Project(rolled,new(0,-1,5),aspect)!.Value;
      Check(MathF.Abs(a.X-b.X)>.02f && MathF.Abs(MathF.Atan2((b.X-a.X)*aspect,b.Y-a.Y))-20*D<1e-3f,"roll turns the picture by its angle");
      var view=CameraShots.View(ahead with {Position=new(4,5,6)}); Check(Vector3.Distance(Vector3.Transform(new Vector3(4,5,6),view),Vector3.Zero)<1e-4f,"the camera is where its view starts");
      Check(CameraShots.Aim(Vector3.Zero,-Vector3.UnitY,0,1).Pitch<=CameraShots.MaxPitch && CameraShots.Aim(Vector3.Zero,Vector3.UnitZ,0,999).Fov==CameraShots.MaxFov,"the tilt and the lens are kept in what the free camera allows"); }
    Check(MathF.Abs(CameraShots.ScreenFov(40*D,1)-40*D)<1e-6f && CameraShots.ScreenFov(40*D,.5f)>40*D && ScreenPart.Fit(9/16f,aspect).Height==1 && MathF.Abs(ScreenPart.Fit(9/16f,aspect).Width-(9/16f)/aspect)<1e-5f && MathF.Abs(ScreenPart.Fit(3,aspect).Height-aspect/3)<1e-5f,"a picture of another shape is fitted into the screen");

    // The usual angles, for a small, a usual and a tall character facing any way.
    foreach(var (height,turn) in new[]{(.8f,0f),(1.55f,1.2f),(2f,-2.6f)})
    {
        var front=new Vector3(MathF.Sin(turn),0,MathF.Cos(turn)); var feet=new Vector3(-30,12,80);
        var body=new CameraBody(feet,feet+Vector3.UnitY*height*.32f,feet+Vector3.UnitY*height*.61f,feet+Vector3.UnitY*height,front);
        foreach(var k in CameraShots.Kinds) foreach(bool other in new[]{false,true}) foreach(var part in new[]{ScreenPart.Whole,new ScreenPart(.2f,0,.5f,1)})
        {
            string what=$"{k.Name} height {height} {(other?"other side":"")} {(part.Width<1?"cut":"")}";
            var pose=CameraShots.Shot(k.Angle,body,aspect,other,part);
            Check(float.IsFinite(pose.Position.X+pose.Position.Y+pose.Position.Z+pose.Yaw+pose.Pitch+pose.Roll+pose.Fov),what+": the camera is found");
            Check(pose.Position.Y>feet.Y+.02f,what+": the camera is above the ground");
            Check(MathF.Abs(pose.Fov-CameraShots.ScreenFov(k.Lens*D,part.Height))<1.5f*D,what+": it has the angle's lens");
            var head=CameraShots.Project(pose,body.Head,aspect); var low=CameraShots.Project(pose,body.Point(k.Lower),aspect);
            Check(head is not null && low is not null,what+": the character is in front of the camera");
            if(head is null || low is null) continue;
            // A turned camera turns where the character should be, around the middle of the frame.
            var down=CameraShots.ImageDown((other?-k.Roll:k.Roll)*D,aspect); var mid=part.ToScreen(new(.5f,.5f));
            Vector2 Want(float along){float o=part.ToScreen(new(.5f,along)).Y-mid.Y; return mid+new Vector2(o*down.X/aspect,o*down.Y);}
            var wantHead=Want(k.HeadAt); var wantLow=Want(k.LowerAt);
            // A wide lens off the middle of the screen leans the character a little.
            float near=k.Lens>=60 && part.Width<1 ? .04f : .02f;
            Check(Vector2.Distance(head.Value,wantHead)<near && Vector2.Distance(low.Value,wantLow)<near+.02f,what+": the character fills the frame as the angle says");
            Check(MathF.Abs(pose.Roll-(other?-k.Roll:k.Roll)*D)<4*D,what+": it is turned as the angle says");
            var side=CameraShots.Level(pose.Position-feet,front); float around=MathF.Acos(Math.Clamp(Vector3.Dot(side,front),-1,1))/D;
            if(k.Angle!=CameraAngle.BirdsEye) Check(MathF.Abs(around-k.Turn)<10,what+": it is that far around the character");
            if(k.Angle==CameraAngle.WormsEye) Check(pose.Position.Y<body.Knees.Y && pose.Pitch<-10*D,what+": a worm's eye is low and looks up");
            if(k.Angle==CameraAngle.Low) Check(pose.Position.Y<body.Waist.Y && pose.Pitch<0,what+": a low angle looks up");
            if(k.Angle==CameraAngle.High) Check(pose.Position.Y>body.Head.Y && pose.Pitch>20*D,what+": a high angle looks down");
            if(k.Angle==CameraAngle.BirdsEye) Check(pose.Position.Y>body.Head.Y+height*.5f && pose.Pitch>60*D,what+": a bird's eye looks steeply down from high above");
            if(k.Angle is CameraAngle.EyeCloseUp or CameraAngle.EyeHalf) Check(MathF.Abs(pose.Position.Y-body.Head.Y)<.08f*height,what+": eye level is at the eyes");
            if(other && k.Turn!=0) { var first=CameraShots.Shot(k.Angle,body,aspect,false,part); var s1=CameraShots.Level(first.Position-feet,front); var s2=side;
                Check(MathF.Abs(Vector3.Dot(s1,front)-Vector3.Dot(s2,front))<.03f && Vector3.Dot(Vector3.Cross(front,s1),Vector3.Cross(front,s2))<0,what+": the other side is the mirror"); }
        }
    }

    // Matching a picture: the marks a known camera makes give that camera back.
    { var feet=new Vector3(10,0,5); var body=new CameraBody(feet,feet+new Vector3(.02f,.5f,0),feet+new Vector3(0,.95f,.03f),feet+new Vector3(.01f,1.55f,.05f),Vector3.UnitZ); var rnd=new Random(11);
      int exact=0,auto=0,tries=0; double slowest=0;
      for(int t=0;t<60;t++)
      {
        var lens=(CameraLens)(1+t%3); float dist=.6f+rnd.NextSingle()*6, h=.04f+rnd.NextSingle()*3.5f, around=(rnd.NextSingle()*2-1)*2.8f;
        var side=Vector3.Transform(Vector3.UnitZ,Quaternion.CreateFromAxisAngle(Vector3.UnitY,around)); var at=feet+side*dist+Vector3.UnitY*h;
        var truth=CameraShots.Aim(at,body.Waist+new Vector3(0,(rnd.NextSingle()-.5f)*.8f,0)-at,(rnd.NextSingle()-.5f)*.4f,CameraShots.LensFov(lens));
        var part=t%2==0?ScreenPart.Whole:ScreenPart.Fit(9/16f,aspect);
        var marks=new Dictionary<BodyMark,Vector2>(); bool shown=true;
        foreach(var m in new[]{BodyMark.Head,BodyMark.Waist,BodyMark.Feet}) { var s=CameraShots.Project(truth,body.Point(m),aspect); if(s is null){shown=false;break;} marks[m]=new((s.Value.X-part.X)/part.Width,(s.Value.Y-part.Y)/part.Height); }
        if(!shown) continue; tries++;
        // The horizon the truth has: where level directions far away land, through the middle of the picture.
        var flat=CameraShots.Level(truth.Forward,Vector3.UnitZ); var p=CameraShots.Project(truth,at+Vector3.Transform(flat,Quaternion.CreateFromAxisAngle(Vector3.UnitY,.2f))*1e4f,aspect)!.Value; var q=CameraShots.Project(truth,at+Vector3.Transform(flat,Quaternion.CreateFromAxisAngle(Vector3.UnitY,-.2f))*1e4f,aspect)!.Value;
        float slope=(q.Y-p.Y)/((q.X-p.X)*aspect), atMiddle=p.Y+slope*(part.X+part.Width/2-p.X)*aspect; float onPicture=(atMiddle-part.Y)/part.Height, tilt=-MathF.Atan(slope*part.Height/part.Height)/D;
        var pic=new PictureMarks{Body=marks,Horizon=onPicture,HorizonTilt=tilt};
        var sw=System.Diagnostics.Stopwatch.StartNew(); var got=CameraShots.Match(pic,body,side,aspect,part,lens); slowest=Math.Max(slowest,sw.Elapsed.TotalMilliseconds);
        if(Vector3.Distance(got.Pose.Position,truth.Position)<.02f && MathF.Abs(got.Pose.Fov-truth.Fov)<.5f*D && MathF.Abs(got.Pose.Roll-truth.Roll)<.5f*D && got.Error<.002f) exact++;
        var free=CameraShots.Match(pic,body,side,aspect,part); if(free.Error<.01f) auto++;
      }
      Check(tries>40 && exact==tries,$"with the lens known, the marks give the camera back ({exact} of {tries})");
      Check(auto==tries,$"with the lens found, the character lands on the marks ({auto} of {tries})");
      Check(slowest<500,"matching a picture is quick");
      var two=CameraShots.Match(new PictureMarks{Body=new(){[BodyMark.Head]=new(.5f,.2f),[BodyMark.Feet]=new(.5f,.9f),[BodyMark.Waist]=new(float.NaN,.5f)}},body,Vector3.UnitZ,aspect,ScreenPart.Whole);
      Check(two.Guessed && MathF.Abs(two.Pose.Pitch)<2*D && two.Error<.005f,"two marks and no horizon: a level camera, and it says it guessed");
      bool refused=false; try { CameraShots.Match(new PictureMarks{Body=new()},body,Vector3.UnitZ,aspect,ScreenPart.Whole); } catch(ArgumentException) { refused=true; } Check(refused,"no marks is not enough");
      // A worm's eye drawing: the horizon at the feet puts the camera on the ground, looking up.
      var worm=CameraShots.Match(new PictureMarks{Body=new(){[BodyMark.Head]=new(.6f,.07f),[BodyMark.Waist]=new(.62f,.31f),[BodyMark.Knees]=new(.58f,.62f),[BodyMark.Feet]=new(.5f,.92f)},Horizon=.9f},body,Vector3.UnitZ,aspect,ScreenPart.Fit(9/16f,aspect),CameraLens.Wide);
      Check(worm.Pose.Position.Y<.2f && worm.Pose.Pitch<-15*D && !worm.Guessed,"a worm's eye drawing puts the camera on the ground looking up");
      // A picture taken with a turned camera: the horizon rises to the right and the character leans with it.
      foreach(float turn in new[]{12f,-20f})
      { var dn=CameraShots.ImageDown(turn*D,aspect); Vector2 On(float y)=>new(.5f+(y-.5f)*dn.X/aspect,.5f+(y-.5f)*dn.Y);
        var tilted=CameraShots.Match(new PictureMarks{Body=new(){[BodyMark.Head]=On(.2f),[BodyMark.Waist]=On(.55f),[BodyMark.Feet]=On(.9f)},Horizon=.5f,HorizonTilt=turn},body,Vector3.UnitZ,aspect,ScreenPart.Whole,CameraLens.Normal);
        Check(MathF.Abs(tilted.Pose.Roll-turn*D)<1.5f*D,$"a horizon rising {turn} degrees to the right turns the camera that much"); } }
}
{ // After rc34 was tried in game: one mark, a lens the game cannot give, and setting the game's lens
    const float D=CameraShots.Degree; float aspect=16/9f;
    var feet=new Vector3(10,0,5); var body=new CameraBody(feet,feet+new Vector3(.02f,.5f,0),feet+new Vector3(0,.95f,.03f),feet+new Vector3(.01f,1.55f,.05f),Vector3.UnitZ);
    Check(Vector2.Distance(CameraShots.JustOutside(new(.5f,.5f),1,0,ScreenPart.Whole,aspect),new(.5f,-.04f))<1e-4f && MathF.Abs(CameraShots.JustOutside(new(.5f,.3f),-1,0,ScreenPart.Whole,aspect).Y-1.04f)<1e-4f,"just outside the picture, straight up or down from a mark");
    { var o=CameraShots.JustOutside(new(.5f,.5f),1,20*D,ScreenPart.Whole,aspect); var d=new Vector2((o.X-.5f)*aspect,o.Y-.5f); Check(o.Y<0 && o.X<.5f && MathF.Abs(MathF.Atan2(-d.X,-d.Y)-20*D)<1e-3f,"with a tilted horizon, up the picture leans with it");
      var part=ScreenPart.Fit(9/16f,aspect); var q=CameraShots.JustOutside(part.ToScreen(new(.5f,.9f)),1,0,part,aspect); Check(MathF.Abs(q.Y+.04f)<1e-4f && MathF.Abs(q.X-part.ToScreen(new(.5f,.9f)).X)<1e-5f,"just outside the picture where it lies on the screen"); }
    // A close drawing of the shoes: only the feet are marked, with the horizon a little above them.
    var sketch=ScreenPart.Fit(474/423f,aspect);
    foreach(var lens in new[]{CameraLens.Wide,CameraLens.Normal,CameraLens.Auto}) foreach(float? horizon in new float?[]{.45f,null})
    { string what=$"feet only, {lens} lens, {(horizon is null?"no horizon":"with the horizon")}";
      var m=CameraShots.Match(new PictureMarks{Body=new(){[BodyMark.Feet]=new(.34f,.55f)},Horizon=horizon},body,Vector3.UnitZ,aspect,sketch,lens);
      var f=CameraShots.Project(m.Pose,body.Feet,aspect); var k=CameraShots.Project(m.Pose,body.Knees,aspect);
      Check(m.Guessed && f is not null && Vector2.Distance(f.Value,sketch.ToScreen(new(.34f,.55f)))<.01f && m.Error<.01f,what+$": the feet land on the mark, and it says it guessed [{m.Guessed} {f} want {sketch.ToScreen(new(.34f,.55f))} err {m.Error} knees {k} pos {m.Pose.Position-body.Feet} pitch {m.Pose.Pitch/D} fov {m.Pose.Fov/D}]");
      Check(k is not null && k.Value.Y<sketch.Y && k.Value.Y>sketch.Y-.12f,what+": the knees are just above the picture");
      Check(m.Pose.Position.Y<body.Knees.Y && Vector3.Distance(m.Pose.Position,body.Feet)<1.5f,what+": the camera is low and close to the shoes");
      if(horizon is null) Check(MathF.Abs(m.Pose.Pitch)<3*D,what+": without the horizon the camera is level"); }
    { var face=CameraShots.Match(new PictureMarks{Body=new(){[BodyMark.Head]=new(.5f,.4f)},Horizon=.4f},body,Vector3.UnitZ,aspect,ScreenPart.Whole,CameraLens.Normal);
      var w=CameraShots.Project(face.Pose,body.Waist,aspect); Check(w is not null && w.Value.Y>1 && w.Value.Y<1.12f && MathF.Abs(face.Pose.Position.Y-body.Head.Y)<.1f,"only the head marked: the waist is just below the picture, and the camera is at eye level"); }
    // The game cannot give the lens: the camera is found again for the lens it gives.
    foreach(var k in CameraShots.Kinds) foreach(float give in new[]{18f,60f,100f})
    { var first=CameraShots.Shot(k.Angle,body,aspect); var again=CameraShots.Shot(k.Angle,body,aspect,false,null,give*D);
      Check(MathF.Abs(again.Fov-give*D)<.2f*D,$"{k.Name} at {give} degrees: it keeps the lens the game gives");
      var h1=CameraShots.Project(first,body.Head,aspect); var h2=CameraShots.Project(again,body.Head,aspect);
      Check(h1 is not null && h2 is not null && Vector2.Distance(h1.Value,h2.Value)<.05f,$"{k.Name} at {give} degrees: the head is still where the angle puts it"); }
    { var marks=new PictureMarks{Body=new(){[BodyMark.Head]=new(.6f,.07f),[BodyMark.Waist]=new(.62f,.31f),[BodyMark.Knees]=new(.58f,.62f),[BodyMark.Feet]=new(.5f,.92f)},Horizon=.9f};
      var m=CameraShots.Match(marks,body,Vector3.UnitZ,aspect,ScreenPart.Fit(9/16f,aspect),CameraLens.Wide,60*D); Check(MathF.Abs(m.Pose.Fov-60*D)<.2f*D && m.Error<.08f,"matching a picture keeps the lens the game gives"); }
    // Setting the game's lens through Brio's offset, against a game that eases its lens, shows it late, or turns it the other way.
    static (LensResult? Result,int Frames) Lens(float want,float slope,float ease,int late,float most=170,bool frozen=false)
    { const float D=CameraShots.Degree; var c=new LensControl(want*D,-44*D,120*D); float zoom=0, shown=45*D; var seen=new Queue<float>(); int f=0;
      for(;f<5000 && c.Result is null;f++){ float target=Math.Clamp(45*D+slope*zoom,1*D,most*D); if(!frozen) shown+=(target-shown)*ease; seen.Enqueue(shown); float now=seen.Count>late?seen.Dequeue():seen.Peek(); if(c.Frame(zoom,now) is float next) zoom=next; }
      return (c.Result,f); }
    int reached=0,cases=0,slow=0;
    foreach(float slope in new[]{1f,-1f,.5f,2.5f}) foreach(float ease in new[]{1f,.3f,.1f}) foreach(int late in new[]{0,1,4}) foreach(float want in new[]{15f,28f,38f,50f,85f,110f})
    { if(45+slope*120<want && 45+slope*-44<want || 45+slope*120>want && 45+slope*-44>want) continue; cases++;
      var (r,frames)=Lens(want,slope,ease,late); if(r is {Outcome:LensOutcome.Reached} && MathF.Abs(r.Fov-want*D)<LensControl.Close*1.2f) reached++; else Console.WriteLine($"LENSMISS slope {slope} ease {ease} late {late} want {want}: {r?.Outcome} {r?.Fov/D} after {frames}"); if(frames>900) slow++; }
    Check(cases>150 && reached==cases,$"the lens is reached however the game eases, delays or turns it ({reached} of {cases})");
    Check(slow==0,"the lens is set within a few seconds");
    { var (r,_)=Lens(120,1,.3f,1,most:100); Check(r is not null && r.Outcome!=LensOutcome.Reached && MathF.Abs(r.Fov-100*CameraShots.Degree)<1*CameraShots.Degree,"a lens past what the game allows stops at the game's widest"); }
    { var (r,f)=Lens(30,1,.3f,1,frozen:true); Check(r is {Outcome:LensOutcome.Stuck} && f<400,"a game that does not change its lens is noticed"); }
    { var (r,_)=Lens(.5f,1,1,0); Check(r is not null && r.Outcome!=LensOutcome.Reached && r.Fov>=1*CameraShots.Degree-1e-4f,"a lens past Brio's least stops there"); }
}
{ // Lighting to suit each camera angle, and a camera angle to suit each lighting
    const float D=CameraShots.Degree; float aspect=16/9f;
    Check(ShotLighting.ForAngles.Select(x=>x.Angle).SequenceEqual(CameraShots.Kinds.Select(x=>x.Angle)),"every camera angle has a lighting, in the angles' order");
    Check(ShotLighting.ForLights.Select(x=>x.Light).SequenceEqual(Enum.GetValues<Style>()),"every lighting has a camera angle, in the styles' order");
    Check(ShotLighting.ForAngles.All(x=>x.Why.Length>20 && x.Why.EndsWith('.')) && ShotLighting.ForLights.All(x=>x.Why.Length>20 && x.Why.EndsWith('.')),"each pairing says why");
    int both=ShotLighting.ForAngles.Count(x=>ShotLighting.CameraFor(x.Light).Angle==x.Angle);
    Check(both>=8,$"most pairings agree both ways ({both} of {ShotLighting.ForAngles.Length})");
    // Each angle's camera, lit with its lighting: the lights are found, near the character, and the face is lit from the camera's side.
    var feet=new Vector3(3,0,-2); var body=new CameraBody(feet,feet+Vector3.UnitY*.5f,feet+Vector3.UnitY*.95f,feet+Vector3.UnitY*1.55f,Vector3.UnitZ);
    var litOne=new Subject(body.Head,Quaternion.Identity,body.Waist,1.6f);
    foreach(var k in CameraShots.Kinds) foreach(bool other in new[]{false,true})
    { var light=ShotLighting.LightFor(k.Angle).Light; string what=$"{k.Name} lit with {Lighting.StyleNames[(int)light]}{(other?", other side":"")}";
      var pose=CameraShots.Shot(k.Angle,body,aspect,other);
      var up=Vector3.Transform(Vector3.UnitY,Quaternion.Inverse(Quaternion.CreateFromRotationMatrix(CameraShots.View(pose))));
      var s=new Settings(); Lighting.UseStyle(s,light);
      if(Lighting.AutoMirror(litOne,pose.Position,s) is bool side) s.Mirror=side;
      var rig=Lighting.Calculate(litOne,pose.Position,up,s);
      Check(rig.Lamps.Length>0 && rig.Lamps.All(l=>float.IsFinite(l.Position.X+l.Position.Y+l.Position.Z) && Vector3.Distance(l.Position,body.Head)<20),what+": the lights are near the character");
      var key=rig.Lamps.FirstOrDefault(l=>l.Role=="Key");
      if(key is not null && k.Angle!=CameraAngle.Behind && light is not Style.Rim and not Style.DoubleRim)
      { var toCam=CameraShots.Level(pose.Position-body.Head,Vector3.UnitZ); var toKey=CameraShots.Level(key.Position-body.Head,Vector3.UnitZ);
        Check(Vector3.Dot(toCam,toKey)>-.2f,what+": the key is on the camera's side of the character"); } }
    { var s=new Settings(); Lighting.UseStyle(s,Style.HighKey); Check(s.Style==Style.HighKey && s.Background==1,"choosing high key lights the background");
      Lighting.UseStyle(s,Style.Rembrandt); Check(s.Background==0 && s.Elevation==Lighting.DefaultElevation(Style.Rembrandt),"choosing another style puts the background light and key height back");
      s.Elevation=50; s.Background=2; Lighting.UseStyle(s,Style.Loop); Check(s.Elevation==50 && s.Background==2,"a key height or background light set by hand is kept");
      Lighting.UseStyle(s,Style.DoubleRim); Check(s.Focus,"double rim focuses the beams"); }
}
{ // The Frontier themes, one for each kind of place
    Check(ZoneLooks.All.Length==14,"fourteen Frontier themes");
    Check(ZoneLooks.All.Select(x=>x.Key).Distinct().Count()==ZoneLooks.All.Length && ZoneLooks.All.Select(x=>x.Name).Distinct().Count()==ZoneLooks.All.Length,"every Frontier theme has its own key and name");
    Check(ZoneLooks.All.All(x=>x.Key.StartsWith(ZoneLooks.KeyPrefix) && x.Name.StartsWith(ZoneLooks.Family+" ") && x.About.Length>20 && x.About.EndsWith('.')),"every Frontier theme is named for the family and says what it looks like");
    string[] glassworkNames=["neutral","neutral-light","liquid","liquid-light","eorzea","eorzea-light","minimal","minimal-light","high-contrast","high-contrast-light","retro","retro-light","classic","classic-light","clear-blue","clear-blue-light","clear-grey","clear-grey-light","clear-green","clear-green-light","clear-pink","clear-pink-light","aurora","aurora-light","catppuccin","catppuccin-light","nord","nord-light"];
    Check(ZoneLooks.All.All(x=>!glassworkNames.Contains(x.Key)),"no Frontier key is a Glasswork look's name");
    Check(ZoneLooks.Find("FRONTIER-FOREST")?.Name=="Frontier Forest" && ZoneLooks.Find("eorzea")==null && ZoneLooks.Find(null)==null && ZoneLooks.Find("")==null,"themes are found by key, ignoring case, and nothing else is");
    Check(ZoneLooks.All.Select(x=>x.Accent).Distinct().Count()==ZoneLooks.All.Length,"every Frontier theme has its own accent");
    foreach(var z in ZoneLooks.All)
    {
        var t=ZoneLooks.Tokens(z); var bg=Rgba.Hex(z.Background);
        Check(z.Light==(bg.Luminance>.35f),z.Name+": light themes have a light window and dark ones a dark window");
        foreach(var c in ZoneLooks.Audit(t)) Check(c.Passes,$"{z.Name}: {c.Pair} {c.Ratio:0.00}:1, needs {c.Required}:1");
        Check(ZoneLooks.Audit(t).Length==17,z.Name+": every pair Glasswork checks is measured");
        Check(t.Card.A==ZoneLooks.CardOpacity && t.Background.A==1 && t.Input.A==1,z.Name+": the cards are glass and the window and inputs are solid");
        Check(Rgba.Contrast(t.Accent,bg)>=3,z.Name+": the accent stands out from the window");
    }
    Check(Math.Abs(Rgba.Contrast(Rgba.Hex(0xFFFFFF),Rgba.Hex(0x000000))-21)<.01f && Math.Abs(Rgba.Contrast(Rgba.Hex(0x777777),Rgba.Hex(0x777777))-1)<.001f,"contrast runs from 1 to 21");
    Check(Math.Abs(Rgba.Contrast(Rgba.Hex(0x767676),Rgba.Hex(0xFFFFFF))-4.54f)<.02f,"contrast matches the WCAG example (#767676 on white, 4.54:1)");
    Check(Rgba.Hex(0xFF0000,.5f).Over(Rgba.Hex(0x0000FF))==new Rgba(.5f,0,.5f),"blending over another color mixes by opacity");
}
{ // Surroundings to suit each light style: haze, a breeze and a wet sheen
    Check(StyleSurroundings.ForStyles.Select(x=>x.Style).SequenceEqual(Enum.GetValues<Style>()),"every style has surroundings, in the styles' order");
    Check(StyleSurroundings.ForStyles.All(x=>x.Why.Length>20 && x.Why.EndsWith('.')),"each style says why");
    Check(StyleSurroundings.ForStyles.All(x=>x.Haze is >=0 and <=1 && x.Breeze is >=0 and <=1 && x.Wet is >=0 and <=1
        && x.HazeColor.X is >=0 and <=1 && x.HazeColor.Y is >=0 and <=1 && x.HazeColor.Z is >=0 and <=1),"every amount and haze color is between 0 and 1");
    Check(StyleSurroundings.For(Style.Flat).Haze==0 && StyleSurroundings.For(Style.Flat).Breeze==0 && StyleSurroundings.For(Style.Flat).Wet==0,"flat light adds nothing");
    foreach(var st in new[]{Style.Cinematic,Style.LowKey,Style.NeonCyberpunk,Style.Rim,Style.DoubleRim}) Check(StyleSurroundings.For(st).Haze>=.3f,$"{st} brings a haze");
    foreach(var st in new[]{Style.Loop,Style.Butterfly,Style.Clamshell,Style.ThreePoint}) Check(StyleSurroundings.For(st).Haze==0,$"{st} keeps the air clear for the face");
    Check(Enum.GetValues<Style>().Where(x=>StyleSurroundings.For(x).Wet>0).SequenceEqual(new[]{Style.NeonCyberpunk}),"only neon is wet without water");
    var cine=StyleSurroundings.Choose(Style.Cinematic,Framing.FullBody,false,1);
    Check(cine.Haze==.5f && cine.Breeze==.3f && cine.Wet==0,"cinematic at full strength, full body");
    Check(StyleSurroundings.Choose(Style.Cinematic,Framing.Portrait,false,1).Breeze<StyleSurroundings.Choose(Style.Cinematic,Framing.HalfBody,false,1).Breeze
        && StyleSurroundings.Choose(Style.Cinematic,Framing.HalfBody,false,1).Breeze<cine.Breeze,"less breeze the closer the picture");
    var wetLoop=StyleSurroundings.Choose(Style.Loop,Framing.HalfBody,true,1);
    Check(wetLoop.Wet==StyleSurroundings.WaterWet && wetLoop.Why.Contains("Water"),"water in the picture makes the character wet and says so");
    Check(StyleSurroundings.Choose(Style.Loop,Framing.HalfBody,true,1,wet:false).Wet==0 && !StyleSurroundings.Choose(Style.Loop,Framing.HalfBody,true,1,wet:false).Why.Contains("Water"),"wet sheen off keeps them dry");
    Check(StyleSurroundings.Choose(Style.Cinematic,Framing.FullBody,false,1,haze:false).Haze==0 && StyleSurroundings.Choose(Style.Cinematic,Framing.FullBody,false,1,breeze:false).Breeze==0,"haze and breeze switch off on their own");
    Check(StyleSurroundings.Choose(Style.Cinematic,Framing.FullBody,false,0).Empty,"strength 0 adds nothing");
    Check(StyleSurroundings.Choose(Style.NeonCyberpunk,Framing.FullBody,true,StyleSurroundings.MaxStrength) is {Haze:<=1,Breeze:<=1.5f,Wet:<=1},"the most strength stays in range");
    Check(StyleSurroundings.Choose(Style.Cinematic,Framing.FullBody,false,float.NaN)==cine,"a broken strength counts as 1");
    // Fog, from a zone's own fog.
    var zones=new[]{ new FogValues(new(.5f,.6f,.7f,1),300,10,.2f), new FogValues(new(1,1,1,.5f),40,60,.9f), new FogValues(new(0,0,0,1),3,0,0), new FogValues(new(.2f,.2f,.2f,1),1000,0,0) };
    foreach(var z in zones)
    {
        Check(StyleSurroundings.Fog(z,0,new(1,0,0))==z,$"no haze leaves fog at {z.Distance} as it is");
        var prev=z;
        foreach(float h in new[]{.25f,.5f,.75f,1f})
        {
            var f=StyleSurroundings.Fog(z,h,new(.6f,.7f,.8f)); string what=$"haze {h} on fog at {z.Distance}";
            Check(f.Distance<=z.Distance && f.Thickness>=z.Thickness && f.Opacity>=z.Opacity,what+": only nearer, thicker and more opaque");
            Check(f.Distance>=Math.Min(z.Distance,StyleSurroundings.NearestFog),what+": never starts on the character's face");
            Check(f.Thickness<=100 && f.Opacity<=Math.Max(1,z.Opacity) && f.Color.W==z.Color.W && float.IsFinite(f.Color.X+f.Color.Y+f.Color.Z),what+": stays in the game's ranges and keeps the alpha");
            Check(f.Distance<=prev.Distance && f.Thickness>=prev.Thickness && f.Opacity>=prev.Opacity,what+": more haze is more fog");
            Check(StyleSurroundings.Fog(z,h,new(.6f,.7f,.8f))==f,what+": the same again gives the same fog");
            prev=f;
        }
    }
    Check(StyleSurroundings.Fog(zones[0],1,new(1,0,0)).Color.X>zones[0].Color.X,"the haze takes on its color");
    Check(StyleSurroundings.Wind(.2f,0)==.2f && StyleSurroundings.Wind(.2f,.5f)==.5f && StyleSurroundings.Wind(1.2f,.5f)==1.2f && StyleSurroundings.Wind(0,1.5f)<=1.5f,"a breeze is never slower than the zone's wind");
    Check(StyleSurroundings.Wetness(.1f,.5f,0)==(.1f,.5f) && StyleSurroundings.Wetness(0,0,.6f)==(.6f,3) && StyleSurroundings.Wetness(.9f,3,.6f)==(.9f,3),"wetness is never drier than the character already is");
    // Settings.
    var plain=new Settings(); Check(!plain.Surroundings && plain.SurroundingsStrength==1 && plain.Haze && plain.Breeze && plain.Wet,"surroundings start off, at full strength with every part on");
    var oldPreset=System.Text.Json.JsonSerializer.Deserialize<Settings>("{\"Style\":9}")!; oldPreset.Validate();
    Check(!oldPreset.Surroundings && oldPreset.SurroundingsStrength==1,"an older preset loads with surroundings off");
    bool refused=false; try { (new Settings{SurroundingsStrength=3}).Validate(); } catch(ArgumentException) { refused=true; }
    Check(refused,"too much strength is refused in a preset");
    refused=false; try { (new Settings{SurroundingsStrength=float.NaN}).Validate(); } catch(ArgumentException) { refused=true; }
    Check(refused,"a broken strength is refused in a preset");
}
{ // Camera overlays and stickers on pictures (rc33)
    var when=new DateTime(2026,12,30,14,32,7);
    Check(PictureOverlays.Kinds.Select(x=>x.Overlay).Distinct().Count()==Enum.GetValues<CameraOverlay>().Length && PictureOverlays.Kinds[0].Overlay==CameraOverlay.None && PictureOverlays.Kinds.Select(x=>x.Name).Distinct().Count()==PictureOverlays.Kinds.Length,"every camera overlay is listed once");
    Check(PictureOverlays.Stickers.Select(x=>x.Shape).Distinct().Count()==Enum.GetValues<StickerShape>().Length && PictureOverlays.Stickers.Select(x=>x.Name).Distinct().Count()==PictureOverlays.Stickers.Length,"every sticker is listed once");
    static long Ink(byte[] img){long n=0;for(int i=3;i<img.Length;i+=4)n+=img[i];return n;}
    for(int k=1;k<PictureOverlays.Kinds.Length;k++) foreach(var (w,h) in new[]{(1920,1080),(1080,1920),(3440,1440),(640,400),(32,24),(1,1)})
    {
        var kind=PictureOverlays.Kinds[k]; string what=$"{kind.Name} {w}x{h}";
        var s=new BorderSettings(); s.ChooseOverlay(k);
        Check(s.Overlay==kind.Overlay && s.OverlayColor==kind.Color && s.OverlayText==(kind.Text??"") && s.OverlayLine==(kind.Line??"") && s.Changes,what+": choosing it sets the overlay, its color and its words");
        var img=PictureBorders.Overlay(w,h,s,when); Check(img.Length==w*h*4,what+": has the picture's size");
        if(w<600) continue;
        Check(Ink(img)>0,what+": it draws something");
        Check(img.AsSpan().SequenceEqual(PictureBorders.Overlay(w,h,s,when)),what+": the same settings and time draw the same picture");
        int clear=0,all=0; for(int y=h*2/5;y<h*3/5;y+=3) for(int x=w*2/5;x<w*3/5;x+=3){all++; if(img[(y*w+x)*4+3]<40) clear++;} Check(clear>all*.8f,what+": the middle, where the character is, stays mostly clear");
        var t=s.Copy(); t.OverlayColor=0x102030; Check(!s.Same(t) && !img.AsSpan().SequenceEqual(PictureBorders.Overlay(w,h,t,when)),what+": the color changes it");
        if(PictureOverlays.ShowsText(kind.Overlay)) { var u=s.Copy(); u.OverlayText="DINO 2"; Check(!s.Same(u) && !img.AsSpan().SequenceEqual(PictureBorders.Overlay(w,h,u,when)),what+": the words change it"); }
        if(PictureOverlays.ShowsLine(kind.Overlay)) { var u=s.Copy(); u.OverlayLine="RAWR"; Check(!s.Same(u) && !img.AsSpan().SequenceEqual(PictureBorders.Overlay(w,h,u,when)),what+": the second line changes it"); }
        var later=PictureBorders.Overlay(w,h,s,kind.Overlay==CameraOverlay.Magazine?when.AddMonths(1):kind.Overlay==CameraOverlay.DateStamp?when.AddDays(1):when.AddMinutes(1));
        Check(PictureOverlays.ShowsTime(kind.Overlay)==!img.AsSpan().SequenceEqual(later),what+": only overlays with the time or date change with it");
    }
    { var s=new BorderSettings(); Check(PictureBorders.Top(800,500,s,when).AsSpan().SequenceEqual(PictureBorders.Render(800,500,s)) && PictureBorders.Overlay(800,500,s,when).All(b=>b==0),"no overlay and no sticker draw nothing");
      s.ChooseOverlay(PictureOverlays.IndexOf(CameraOverlay.Viewfinder)); s.ChooseOverlay(0); Check(s.Overlay==CameraOverlay.None && !s.Changes,"choosing no overlay takes it away"); }
    // Words the font can draw.
    Check(PictureOverlays.Clean("Hello, wörld! ~{}",40)=="HELLO, WRLD! " && PictureOverlays.Clean(new string('a',99),24).Length==24 && PictureOverlays.Clean(null,5)=="","words are cleaned to what the font can draw");
    { var s=new BorderSettings{OverlayText="dino\nrex<>",OverlayLine=new string('x',80)}; Check(s.OverlayText=="DINOREX" && s.OverlayLine.Length==PictureOverlays.MaxText,"overlay words are cleaned and capped"); }

    // Stickers.
    Check(new Sticker(StickerShape.Heart){X=2,Y=-1,Size=0,Turn=999,Opacity=0,Color=0xFF123456}==new Sticker(StickerShape.Heart){X=1,Y=0,Size=Sticker.MinSize,Turn=180,Opacity=.05f,Color=0x123456},"sticker values are kept in range");
    Check(new Sticker(StickerShape.Star){X=float.NaN,Size=float.PositiveInfinity}==new Sticker(StickerShape.Star),"broken sticker values fall back to the usual ones");
    { var s=new BorderSettings{Stickers=[.. Enumerable.Range(0,20).Select(i=>new Sticker(StickerShape.Star){X=i/20f})]}; Check(s.Stickers.Length==PictureOverlays.MaxStickers && s.Changes,"at most eight stickers"); s.Stickers=null!; Check(s.Stickers.Length==0 && !s.Changes,"no stickers changes nothing"); }
    foreach(var kind in PictureOverlays.Stickers.Where(x=>x.Shape!=StickerShape.Picture)) foreach(float turn in new[]{0f,35f,-120f})
    {
        int w=1200,h=800; var k=new Sticker(kind.Shape){X=.4f,Y=.55f,Size=.25f,Turn=turn,Color=kind.Color,Text="RAWR!"}; var s=new BorderSettings{Stickers=[k]}; string what=$"{kind.Name} turned {turn}";
        var img=PictureBorders.Overlay(w,h,s,when); Check(Ink(img)>0,what+": it draws something");
        float reach=.85f*.25f*Math.Min(w,h); var mid=new Vector2(.4f*w,.55f*h); bool inside=true;
        for(int y=0;y<h;y+=2) for(int x=0;x<w;x+=2) if(img[(y*w+x)*4+3]>0 && Vector2.Distance(new(x+.5f,y+.5f),mid)>reach) inside=false;
        Check(inside,what+": it stays around its place");
        var moved=PictureBorders.Overlay(w,h,new BorderSettings{Stickers=[k with {X=.6f}]},when); Check(!img.AsSpan().SequenceEqual(moved),what+": moving it moves it");
        var t=new BorderSettings{Stickers=[k with {Size=.4f}]}; Check(!s.Same(t) && Ink(PictureBorders.Overlay(w,h,t,when))>Ink(img),what+": a bigger sticker covers more");
        Check(Ink(PictureBorders.Overlay(w,h,new BorderSettings{Stickers=[k with {Opacity=.3f}]},when))<Ink(img),what+": a fainter sticker covers less");
    }
    { // Under or over the border: a frame border covers the edge of the picture.
        int w=1200,h=800; var under=new BorderSettings{Stickers=[new Sticker(StickerShape.Heart){X=0,Y=.5f,Size=.2f,Color=0xFF0000}]}; under.Choose(PictureBorders.IndexOf(BorderStyle.Frame)); under.Color=0x00FF00;
        var over=under.Copy(); over.Stickers=[under.Stickers[0] with {OverBorder=true}];
        int at=(h/2*w+2)*4; var a=PictureBorders.Overlay(w,h,under,when); var b=PictureBorders.Overlay(w,h,over,when);
        Check(a[at+1]>200 && a[at]<60,"a sticker under the border is covered by it"); Check(b[at]>200 && b[at+1]<120,"a sticker over the border lies on top of it");
        var plain=new byte[w*h*4]; PictureOverlays.DrawStickers(plain,w,h,over,false); Check(plain.All(x=>x==0),"stickers over the border are not drawn under it");
    }
    { // A picture of the user's own.
        int iw=300,ih=150; var px=new byte[iw*ih*4]; for(int y=0;y<ih;y++) for(int x=0;x<iw;x++){int i=(y*iw+x)*4; bool left=x<iw/2; px[i]=(byte)(left?255:0);px[i+1]=0;px[i+2]=(byte)(left?0:255);px[i+3]=(byte)(left?255:0);}
        var image=StickerImage.From(px,iw,ih,iw*4); Check(image.Width==iw && image.Height==ih,"a small sticker picture keeps its size");
        var k=new Sticker(StickerShape.Picture){File="me.png",X=.5f,Y=.5f,Size=.5f}; var s=new BorderSettings{Stickers=[k]}; int w=1000,h=1000;
        Check(PictureBorders.Overlay(w,h,s,when).All(x=>x==0) && PictureBorders.Overlay(w,h,s,when,f=>null).All(x=>x==0),"a sticker picture that could not be read is left out");
        var img=PictureBorders.Overlay(w,h,s,when,f=>f=="me.png"?image:null); int L=(500*w+400)*4,R=(500*w+600)*4;
        Check(img[L]>240 && img[L+3]>240 && img[L+2]<15,"the picture is drawn where the sticker is"); Check(img[R+3]==0,"see-through parts of the picture stay see-through");
        var turned=PictureBorders.Overlay(w,h,new BorderSettings{Stickers=[k with {Turn=180}]},when,f=>image); Check(turned[R]>240 && turned[L+3]==0,"a turned picture is turned");
        var big=new byte[4096*2048*4]; for(int i=0;i<big.Length;i+=8){big[i]=255;big[i+3]=255;} // every other pixel red and opaque, the rest see-through black
        var small=StickerImage.From(big,4096,2048,4096*4); Check(small.Width==1024 && small.Height==512 && small.Pixels[0]==255 && Math.Abs(small.Pixels[3]-128)<=1,"a big sticker picture is made smaller, its see-through pixels not darkening it");
        bool refused=false; try { StickerImage.From(new byte[10],10,10,40); } catch(ArgumentException) { refused=true; } Check(refused,"a sticker picture of the wrong size is refused");
    }
    { // The saved picture is the preview laid over the picture, overlay and stickers included.
        int w=1200,h=800; var s=new BorderSettings{Stickers=[new Sticker(StickerShape.Star){X=.2f,Y=.3f},new Sticker(StickerShape.Bubble){X=.7f,Y=.7f,Text="HI",OverBorder=true}]};
        s.ChooseOverlay(PictureOverlays.IndexOf(CameraOverlay.Recording)); s.Choose(PictureBorders.IndexOf(BorderStyle.Frame)); s.ChooseEffect(LensEffects.IndexOf(LensEffect.Bokeh));
        var flat=new byte[w*h*4]; for(int i=0;i<flat.Length;i+=4){flat[i]=40;flat[i+1]=120;flat[i+2]=200;flat[i+3]=255;}
        var (made,mw,mh)=PictureBorders.Frame(flat,w,h,w*4,s,when); var top=PictureBorders.Overlay(w,h,s,when); bool same=mw==w&&mh==h;
        for(int i=0;i<made.Length && same;i+=4){float a=top[i+3]/255f; for(int c=0;c<3;c++) same&=Math.Abs(made[i+c]-(top[i+c]*a+flat[i+c]*(1-a)))<=2;}
        Check(same,"the saved picture is the preview over the picture, with overlay, stickers, effect and border");
        var p=PictureBorders.RenderPreview(w,h,s,when); Check(p.AsSpan().SequenceEqual(top),"the preview shows the overlay and stickers");
        var square=s.Copy(); square.Shape=PictureShape.Square; var (cut,cw,ch)=PictureBorders.Frame(flat,w,h,w*4,square,when); Check(cw==800&&ch==800,"overlays and stickers work on a cut picture");
        var t=s.Copy(); Check(t.Same(s) && t.Stickers.SequenceEqual(s.Stickers),"a copy is the same"); t.Stickers=[s.Stickers[0] with {Turn=10},s.Stickers[1]]; Check(!t.Same(s) && s.Stickers[0].Turn==0,"changing a copy's sticker leaves the first alone");
        var big=new BorderSettings{Stickers=[.. Enumerable.Range(0,8).Select(i=>new Sticker((StickerShape)(i%6)){X=i/8f,Y=.5f,Size=Sticker.MaxSize})]}; big.ChooseOverlay(PictureOverlays.IndexOf(CameraOverlay.Magazine));
        var sw=System.Diagnostics.Stopwatch.StartNew(); var huge=new byte[3840*2160*4]; PictureBorders.Frame(huge,3840,2160,3840*4,big,when); Check(sw.Elapsed.TotalSeconds<20,"a 4K picture with eight of the biggest stickers is done in time");
    }
}
{ // Borders for pictures
    foreach(var (w,h) in new[]{(1920,1080),(1080,1920),(3440,1440),(64,48),(1,1)}) for(int k=0;k<PictureBorders.Kinds.Length;k++) foreach(float width in new[]{BorderSettings.MinWidth,1f,BorderSettings.MaxWidth})
    {
        var s=new BorderSettings{Width=width}; s.Choose(k); var img=PictureBorders.Render(w,h,s); int A(int x,int y)=>img[(y*w+x)*4+3]; string what=$"{PictureBorders.Kinds[k].Name} {w}x{h} width {width}";
        Check(img.Length==w*h*4,what+": has the picture's size");
        if(w<1000) continue;
        Check(A(w/2,h/2)==0,what+": the middle stays clear");
        int inked=0; for(int i=3;i<img.Length;i+=4) if(img[i]>0) inked++;
        Check(k==0 ? inked==0 : inked>w*h/2000,what+": something is drawn"); 
        bool even=true; for(int y=0;y<h;y+=7) for(int x=0;x<w/2;x+=5) even&=Math.Abs(A(x,y)-A(w-1-x,y))<=2; Check(even,what+": left and right match");
        if(s.Style is not (BorderStyle.Polaroid or BorderStyle.None)) { bool flip=true; for(int y=0;y<h/2;y+=5) for(int x=0;x<w;x+=7) flip&=(s.Style is BorderStyle.Hearts or BorderStyle.Stars or BorderStyle.Moons or BorderStyle.Petals) || Math.Abs(A(x,y)-A(x,h-1-y))<=2; Check(flip,what+": top and bottom match"); }
    }
    for(int k=1;k<PictureBorders.Kinds.Length;k++) { int Inked(float width){var s=new BorderSettings{Width=width}; s.Choose(k); var img=PictureBorders.Render(1600,900,s); int n=0; for(int i=3;i<img.Length;i+=16) n+=img[i]; return n;} int a=Inked(BorderSettings.MinWidth),b=Inked(1),c=Inked(BorderSettings.MaxWidth); Check(a<b && b<c,PictureBorders.Kinds[k].Name+": a bigger size draws a bigger border"); }
    Check(PictureBorders.Kinds.Length>=24,"there are at least 24 border styles");
    // Picture shapes: the saved picture is cut to the shape, and the preview darkens what is cut off.
    foreach(var (w,h) in new[]{(1920,1080),(1080,1920),(3440,1440),(1000,1000),(7,3)}) foreach(var kind in PictureBorders.Shapes) foreach(float at in new[]{-1f,0f,1f})
    {
        var s=new BorderSettings{Shape=kind.Shape,Position=at}; var (x,y,cw,ch)=PictureBorders.Crop(w,h,s); string what=$"{kind.Name} on {w}x{h} at {at}";
        Check(x>=0 && y>=0 && cw>=1 && ch>=1 && x+cw<=w && y+ch<=h && (cw==w || ch==h),what+": the cut lies inside the picture and keeps one whole side");
        if(PictureBorders.Ratio(s) is float r && w>=1000) Check(Math.Abs(cw-ch*r)<=1.01f || (cw==w && ch==h && Math.Abs(w/(float)h-r)<.002f),what+": the cut has the shape");
        if(kind.Shape is PictureShape.Screen or PictureShape.Custom && PictureBorders.Ratio(s)==null) Check((x,y,cw,ch)==(0,0,w,h),what+": the whole picture is kept");
        if(at<0) Check(x==0 && y==0,what+": -1 starts at the left or top"); if(at>0) Check(x+cw==w && y+ch==h,what+": 1 ends at the right or bottom");
        if(at==0) Check(Math.Abs(x-(w-x-cw))<=1 && Math.Abs(y-(h-y-ch))<=1,what+": 0 is the middle");
    }
    { var c=new BorderSettings{Shape=PictureShape.Custom,ShapeWidth=1,ShapeHeight=1}; Check(PictureBorders.Crop(1920,1080,c)==(420,0,1080,1080),"a custom 1 by 1 is square");
      c.ShapeWidth=999; c.ShapeHeight=float.NaN; Check(PictureBorders.Ratio(c)==BorderSettings.MaxShapeSide,"custom sides are kept in range");
      var d=new BorderSettings{Shape=PictureShape.Phone9x16}; var e=d.Copy(); Check(d.Same(e),"a copy is the same"); e.Position=.5f; Check(!d.Same(e),"moving the cut changes the settings"); e=d.Copy(); e.Shape=PictureShape.Square; Check(!d.Same(e),"another shape changes the settings"); }
    { int qw=640,qh=360,qpitch=qw*4+12; var qpic=new byte[qpitch*qh]; new Random(7).NextBytes(qpic);
      foreach(var kind in PictureBorders.Shapes) foreach(var style in new[]{BorderStyle.None,BorderStyle.Frame,BorderStyle.Petals}) { var s=new BorderSettings{Shape=kind.Shape,Position=.3f}; s.Choose(PictureBorders.IndexOf(style)); var (x,y,cw,ch)=PictureBorders.Crop(qw,qh,s);
        var (made,mw,mh)=PictureBorders.Frame(qpic,qw,qh,qpitch,s); var cut=new byte[cw*ch*4]; for(int r=0;r<ch;r++) Array.Copy(qpic,(y+r)*qpitch+x*4,cut,r*cw*4,cw*4); var want=PictureBorders.Compose(cut,cw,ch,cw*4,s);
        Check(mw==cw && mh==ch && made.AsSpan().SequenceEqual(want),$"{kind.Name} with {style}: the saved picture is the cut with the border");
        var view=PictureBorders.RenderPreview(qw,qh,s); var inside=PictureBorders.Render(cw,ch,s); bool ok=true;
        for(int yy=0;yy<qh;yy+=3) for(int xx=0;xx<qw;xx+=3) { int o=(yy*qw+xx)*4; bool inCut=xx>=x&&xx<x+cw&&yy>=y&&yy<y+ch; ok&=inCut ? view.AsSpan(o,4).SequenceEqual(inside.AsSpan(((yy-y)*cw+xx-x)*4,4)) : view[o+3]==PictureBorders.OutsideShade && view[o]==0; }
        Check(ok,$"{kind.Name} with {style}: the preview shows the border in the cut and darkens the rest"); } }
    Check(PictureBorders.Shapes.Select(x=>x.Shape).Distinct().Count()==Enum.GetValues<PictureShape>().Length && PictureBorders.Shapes.Select(x=>x.Name).Distinct().Count()==PictureBorders.Shapes.Length,"every picture shape is listed once");
    { var s=new BorderSettings(); s.Choose(PictureBorders.IndexOf(BorderStyle.Cinema)); var img=PictureBorders.Render(1920,1080,s); int open=0; for(int y=0;y<1080;y++) if(img[(y*1920+960)*4+3]<128) open++; Check(Math.Abs(1920f/open-2.39f)<.02f,"cinema bars leave 2.39 to 1"); }
    { var s=new BorderSettings(); s.Choose(PictureBorders.IndexOf(BorderStyle.Polaroid)); var img=PictureBorders.Render(1000,1000,s); int T(int from,int step){int n=0;while(img[((from+n*step)*1000+500)*4+3]>128)n++;return n;} Check(T(999,-1)>2*T(0,1),"an instant photo has a deep lower edge"); }
    // A padded picture, blended by hand.
    int pw=300,ph=200,pitch=pw*4+20; var pic=new byte[pitch*ph]; for(int y=0;y<ph;y++) for(int x=0;x<pw;x++) { int i=y*pitch+x*4; pic[i]=(byte)x; pic[i+1]=(byte)y; pic[i+2]=90; pic[i+3]=0; }
    for(int k=0;k<PictureBorders.Kinds.Length;k++) { var s=new BorderSettings(); s.Choose(k); var over=PictureBorders.Render(pw,ph,s); var made=PictureBorders.Compose(pic,pw,ph,pitch,s); bool same=true;
        for(int y=0;y<ph;y++) for(int x=0;x<pw;x++) { int o=(y*pw+x)*4,i=y*pitch+x*4; float a=over[o+3]/255f; for(int c=0;c<3;c++) same&=Math.Abs(made[o+c]-(over[o+c]*a+pic[i+c]*(1-a)))<=1; same&=made[o+3]==255; } Check(same,PictureBorders.Kinds[k].Name+": the saved picture is the preview over the picture");
        var png=PictureBorders.ToPng(made,pw,ph); Check(png.Length>60 && png[1]=='P' && png[25]==2,"it becomes a PNG");
        // Unpack it again.
        var body=new MemoryStream(); for(int p=8;p<png.Length;) { int n=System.Buffers.Binary.BinaryPrimitives.ReadInt32BigEndian(png.AsSpan(p)); if(System.Text.Encoding.ASCII.GetString(png,p+4,4)=="IDAT") body.Write(png,p+8,n); p+=n+12; } body.Position=0;
        using var z=new System.IO.Compression.ZLibStream(body,System.IO.Compression.CompressionMode.Decompress); var raw=new byte[(pw*3+1)*ph]; z.ReadExactly(raw); bool back=z.ReadByte()<0;
        for(int y=0;y<ph;y++) { int r=y*(pw*3+1); back&=raw[r]==1; for(int j=0;j<pw*3;j++) { if(j>=3) raw[r+1+j]+=raw[r+1+j-3]; back&=raw[r+1+j]==made[(y*pw+j/3)*4+j%3]; } } Check(back,"the PNG holds the same picture"); }
    bool Refuses(Action a) { try { a(); return false; } catch(ArgumentException) { return true; } }
    Check(Refuses(()=>PictureBorders.Render(0,10,new())) && Refuses(()=>PictureBorders.Render(20000,10,new())) && Refuses(()=>PictureBorders.Compose(new byte[10],10,10,40,new())) && Refuses(()=>PictureBorders.ToPng(new byte[10],10,10)),"bad sizes are refused");
    Check(PictureBorders.Kinds.Select(x=>x.Name).Distinct().Count()==PictureBorders.Kinds.Length && Enum.GetValues<BorderStyle>().All(x=>PictureBorders.Kinds[PictureBorders.IndexOf(x)].Style==x),"every border style is listed once");
    var taken=new HashSet<string>(); for(int i=0;i<3;i++) Check(taken.Add(PictureBorders.FileName(new(2026,12,26,14,3,22),taken.Contains)),"a picture never replaces another"); Check(taken.Contains("PortraitLight 2026-12-26 14-03-22.png") && taken.All(n=>n.IndexOfAny(Path.GetInvalidFileNameChars())<0),"file names are plain");
    var pickB=new BorderSettings(); pickB.Choose(99); Check(pickB.Style==PictureBorders.Kinds[^1].Style && !pickB.Same(new()) && pickB.Same(pickB.Copy()),"picking a border brings its colors");
}
// Water (rc25): puddles from the game's water surface, and water effects that can hold still.
{
    var fx=Water.Effects;
    Check(fx.Select(x=>x.Name).Distinct().Count()==fx.Length && fx.Select(x=>x.Path.ToLowerInvariant()).Distinct().Count()==fx.Length,"every water effect is listed once");
    foreach(var e in fx)
    {
        Check(e.Path==e.Path.ToLowerInvariant() && e.Path.EndsWith(".avfx") && (e.Path.StartsWith("vfx/") || e.Path.StartsWith("bg/")) && !e.Path.Contains(' ') && !e.Path.Contains('\\'),$"{e.Name}: a game effect path");
        Check(e.Freeze>=0 && e.Freeze<=Water.MaxFreeze && e.Description.Length>5 && Water.KindName(e.Kind).Length>0,$"{e.Name}: a freeze time and a description");
        Check(EffectGroup.Read(e.Path) is [var only] && only.Path==e.Path,$"{e.Name}: the path stands as a single effect");
    }
    foreach(var kind in Enum.GetValues<WaterKind>()) Check(fx.Count(x=>x.Kind==kind)>=2,$"at least two {Water.KindName(kind).ToLowerInvariant()}");
    Check(Water.PuddleModel.StartsWith("bg/") && Water.PuddleModel.EndsWith(".mdl"),"the puddle is a game model");

    // rc26: the shimmering square of a splash shows as a pale box when held still, so it is switched off.
    Check(fx.Count(x=>x.Shimmer)==6 && Water.HidesShimmer("VFX/common/eff/water_in1f.avfx") && !Water.HidesShimmer("vfx/common/eff/foot_water_a.avfx") && !Water.HidesShimmer("vfx/action/mg_water1/eff/mgc_wter1t0t.avfx"),"the six splashes and ripples with a shimmering square are marked, and nothing else");
    static byte[] B(string tag, params byte[][] inner) { var body=inner.SelectMany(x=>x).ToArray(); var t=System.Text.Encoding.ASCII.GetBytes(tag.PadLeft(4,'\0')); Array.Reverse(t); return [..t,..BitConverter.GetBytes(body.Length),..body,..new byte[(4-body.Length%4)%4]]; }
    static byte[] N(string tag,int v)=>B(tag,BitConverter.GetBytes(v));
    static byte[] Ptcl(int type,int facing,int bends)=>B("Ptcl",N("PrVT",type),N("RBDT",facing),N("CulT",0),B("TC1",N("bEna",1)),B("TD",N("bEna",bends),N("TxNo",0)));
    static byte[] Make(int target)=>[..N("bEnb",1),..N("TgtB",target),..N("CrTm",1)];
    // Squares facing the camera and the screen that bend the picture, a flat ripple that does too, a camera square that does not, and drops.
    byte[] Splash()=>B("AVFX",N("Ver",1),B("Emit",N("EVT",1),B("ItPr",Make(0)),B("ItPr",Make(0),Make(4)),B("ItEm",Make(0))),B("Emit",B("ItPr",Make(1),Make(2),Make(3))),
        Ptcl(8,6,1),Ptcl(8,5,1),Ptcl(8,2,1),Ptcl(8,6,0),Ptcl(1,10,1),B("Tex",[0x61,0]));
    var splash=Splash(); var fresh=splash.ToArray();
    Check(EffectFile.HideShimmer(splash)==3 && EffectFile.HideShimmer(splash)==0,"every emitter item that makes a shimmering square is switched off, in every repeated block");
    Check(splash.Length==fresh.Length && splash.Zip(fresh).Count(z=>z.First!=z.Second)==3,"switching them off changes nothing else");
    var after=splash.AsSpan(); bool offOnly=true;
    for(int at=0;at+12<=after.Length;at+=4) if(after.Slice(at,4).SequenceEqual("bnEb"u8)) { int target=BitConverter.ToInt32(after[(at+20)..]); bool child=at>=16&&fresh.AsSpan(0,at).LastIndexOf("mEtI"u8)>fresh.AsSpan(0,at).LastIndexOf("rPtI"u8); offOnly&=(BitConverter.ToInt32(after[(at+8)..])==0)==(target is 0 or 1 && !child); }
    Check(offOnly,"the ripple lying flat, a square that does not bend the picture, the drops and child emitters are left alone");
    bool sturdy=true; for(int cut=0;cut<fresh.Length;cut++) { var part=fresh[..cut]; sturdy&=EffectFile.HideShimmer(part)>=0; }
    var noise=new Random(9); for(int i=0;i<3000;i++) { var bad=fresh.ToArray(); for(int k=0;k<4;k++) bad[noise.Next(bad.Length)]=(byte)noise.Next(256); sturdy&=EffectFile.HideShimmer(bad)>=0; }
    Check(sturdy && EffectFile.HideShimmer([])==0,"damaged effect files are read safely");

    var p=new PuddleSettings();
    Check(p.Size==1.6f && p.Stretch==1.4f && p.Turn==0 && p.Lift==.02f,"a puddle starts 1.6 m wide, a little oval, just above the ground");
    p.Size=float.NaN; p.Stretch=float.PositiveInfinity; p.Lift=float.NaN; p.Turn=float.NaN;
    Check(p.Size==1.6f && p.Stretch==1 && p.Lift==.02f && p.Turn==0,"broken numbers fall back");
    p.Size=99; p.Stretch=.2f; p.Lift=-1; p.Turn=-30; Check(p.Size==PuddleSettings.MaxSize && p.Stretch==1 && p.Lift==0 && Math.Abs(p.Turn-330)<1e-3f,"puddle settings stay in range and turns wrap");
    p.Turn=720; Check(p.Turn==0,"two full turns are no turn");

    foreach(var ground in new[]{ new Vector3(0,0,0), new Vector3(-167.8f,11.37f,7.95f), new Vector3(512,-80.5f,-300) })
    foreach(var size in new[]{ PuddleSettings.MinSize, 1.6f, 4, PuddleSettings.MaxSize })
    foreach(var stretch in new[]{ 1f, 1.4f, 4 })
    foreach(var turn in new[]{ 0f, 37, 90, 211 })
    foreach(var lift in new[]{ 0f, .02f, PuddleSettings.MaxLift })
    {
        var s=new PuddleSettings{ Size=size, Stretch=stretch, Turn=turn, Lift=lift }; var put=Water.Puddle(ground,s);
        float surface=put.Position.Y+Water.PuddleSurface*put.Scale.Y;
        Check(Math.Abs(surface-(ground.Y+lift))<1e-3f && put.Scale.Y==1,"the water lies the chosen height above the ground");
        Check(Math.Abs(put.Position.X-ground.X)<1e-4f && Math.Abs(put.Position.Z-ground.Z)<1e-4f,"the puddle is centered on the feet");
        Check(Math.Abs(put.Scale.X*Water.PuddleWidth-size)<1e-3f && Math.Abs(put.Scale.Z*Water.PuddleWidth-size*stretch)<1e-3f,"the puddle has the chosen width and length");
        var along=Vector3.Transform(Vector3.UnitZ,put.Rotation); float angle=MathF.Atan2(along.X,along.Z)*180/MathF.PI; float miss=Math.Abs(((angle-turn)%360+540)%360-180);
        Check(miss<.01f && Math.Abs(along.Y)<1e-5f,"the long side points the chosen way and the puddle lies flat");
        Check(Math.Abs(Water.GroundUnder(put,lift)-ground.Y)<1e-3f,"the ground under a puddle can be read back");
    }

    Check(!Water.FreezeDue(100,0) && !Water.FreezeDue(.29f,.3f) && Water.FreezeDue(.3f,.3f) && Water.FreezeDue(5,.3f),"an effect freezes once it has played long enough, and never at Off");
    Check(Water.ClampFreeze(float.NaN)==0 && Water.ClampFreeze(-2)==0 && Water.ClampFreeze(99)==Water.MaxFreeze && Water.ClampFreeze(.45f)==.45f,"freeze times stay in range");
    // Frame by frame, at any speed, it stops within one frame of the chosen moment.
    foreach(var speed in new[]{ .1f, .5f, 1, 2, 4 }) foreach(var fps in new[]{ 30f, 60, 144 }) foreach(var at in new[]{ .05f, .3f, .7f, 2.5f })
    {
        var cycle=new EffectCycle([0f]); cycle.Advance(0); float step=speed/fps; int frames=0;
        while(!Water.FreezeDue(cycle.Time,at) && frames<100000) { cycle.Advance(step); frames++; }
        Check(cycle.Time>=at && cycle.Time-at<=step+1e-5f,$"at speed {speed} and {fps} frames a second, it holds within one frame of {at} s");
    }
}
Console.WriteLine($"PASS: {checks} assertions across placement, selection, head axes, face patterns, side choice, sampling, RGB, authored recipes, scene colors, group coverage, installer identity, preset import, light textures, custom light textures, action effects, backgrounds, picture borders, picture shapes, lens effects, camera overlays, stickers, camera angles, setting the game's lens and water.");
