// SPDX-License-Identifier: GPL-3.0-only
// Portrait Light modifications, 2026; release notices updated 2026-12-13.
using System.Numerics;

namespace PortraitLight.Core;

public readonly record struct ColorRegion(float Left, float Top, float Right, float Bottom)
{
    public bool Contains(float x,float y,float margin=0) => x>=Left-margin && x<=Right+margin && y>=Top-margin && y<=Bottom+margin;
    public bool IsUsable => float.IsFinite(Left+Top+Right+Bottom) && Left>=0 && Top>=0 && Right<=1 && Bottom<=1 && Right-Left>=.025f && Bottom-Top>=.025f;
}
public sealed record ScenePalette(Vector3 Character,Vector3 Background,Vector3 Key,Vector3 Fill,Vector3 Rim,int CharacterSamples,int BackgroundSamples)
{
    // What glows on each side of the character, for the two rear lights of Double rim.
    public Vector3 Left { get; init; } = Vector3.One;
    public Vector3 Right { get; init; } = Vector3.One;
}

public static class AutoColor
{
    public static float Hue(Vector3 c)
    {
        float max=Math.Max(c.X,Math.Max(c.Y,c.Z)), min=Math.Min(c.X,Math.Min(c.Y,c.Z)), d=max-min;
        if(d<1e-6f) return 0;
        float h=max==c.X ? (c.Y-c.Z)/d : max==c.Y ? (c.Z-c.X)/d+2 : (c.X-c.Y)/d+4;
        return (h/6+1)%1;
    }
    public static Vector3 Hsv(float hue,float saturation,float value=1)
    {
        float h=((hue%1)+1)%1*6;
        float c=value*saturation, x=c*(1-Math.Abs(h%2-1)), m=value-c;
        Vector3 rgb=(int)h switch {0=>new(c,x,0),1=>new(x,c,0),2=>new(0,c,x),3=>new(0,x,c),4=>new(x,0,c),_=>new(c,0,x)};
        return rgb+new Vector3(m);
    }
    public static float HueDistance(float a,float b) {float d=Math.Abs(a-b);return Math.Min(d,1-d);}
    private static float Chroma(Vector3 c)=>Math.Max(c.X,Math.Max(c.Y,c.Z))-Math.Min(c.X,Math.Min(c.Y,c.Z));
    private static Vector3 Dominant(List<Vector3> colors)
    {
        var weights=new float[24]; var totals=new Vector3[24];
        foreach(var c in colors) {float w=Chroma(c);int bin=Math.Min(23,(int)(Hue(c)*24));weights[bin]+=w;totals[bin]+=c*w;}
        int best=Array.IndexOf(weights,weights.Max());
        // Neutral scenes should remain neutral rather than assigning hue zero to gray.
        if(weights.Sum()/colors.Count<.055f) return new Vector3(colors.Average(c=>(c.X+c.Y+c.Z)/3));
        return totals[best]/weights[best];
    }
    public static ScenePalette Analyze(ReadOnlySpan<byte> rgba,int width,int height,int pitch,ColorRegion subject)
        => Analyze(rgba,width,height,pitch,new ColorSampleMask(subject,[]));
    public static ScenePalette Analyze(ReadOnlySpan<byte> rgba,int width,int height,int pitch,ColorSampleMask subject)
        => Analyze(rgba,width,height,pitch,subject,ColorMode.SeparateFromBackground);
    public static ScenePalette Analyze(ReadOnlySpan<byte> rgba,int width,int height,int pitch,ColorSampleMask subject,ColorMode mode)
    {
        if(!Enum.IsDefined(mode)) throw new ArgumentException("Invalid Auto Color mode.");
        if(!subject.IsUsable) throw new ArgumentException("Character region is outside the frame or too small. Reframe and sample again.");
        if(width<16 || height<16 || pitch<(long)width*4 || (long)(height-1)*pitch+(long)width*4>rgba.Length)
            throw new ArgumentException("Invalid RGBA capture dimensions or row pitch.");
        var character=new List<Vector3>();var background=new List<Vector3>();var across=new List<(Vector3,float)>();
        int step=Math.Max(1,Math.Min(width,height)/120);
        for(int y=0;y<height;y+=step) for(int x=0;x<width;x+=step)
        {
            int i=y*pitch+x*4;
            var c=new Vector3(rgba[i],rgba[i+1],rgba[i+2])/255;
            float luminance=Vector3.Dot(c,new Vector3(.2126f,.7152f,.0722f));
            if(luminance<.025f || luminance>.96f) continue;
            float u=(x+.5f)/width,v=(y+.5f)/height;
            if(subject.Contains(u,v)) character.Add(c);
            else if(!subject.Contains(u,v,.04f)) {background.Add(c);across.Add((c,u));}
        }
        if(character.Count<24 || background.Count<48) throw new ArgumentException($"Scene samples: character {character.Count}, background {background.Count} (need 24 / 48). Check sampling guides, native UI and framing.");
        var ch=Dominant(character);var bg=Dominant(background);
        float bh=Hue(bg), ah=Hue(ch), bestHue=bh+.5f, bestScore=float.MinValue;
        // Prefer background separation, with a secondary preference for the character's accent hue.
        if(Chroma(bg)<.055f) bestHue=Chroma(ch)>.055f ? ah : .58f;
        else for(int i=0;i<24;i++) {
            float h=i/24f;
            float harmony=Chroma(ch)<.055f ? 0 : Math.Max(1-HueDistance(h,ah)*2,.8f-HueDistance(h,(ah+.5f)%1)*2);
            float score=HueDistance(h,bh)*2+.25f*harmony;
            if(score>bestScore) {bestScore=score;bestHue=h;}
        }
        Vector3 fill=Chroma(bg)>.055f ? Hsv(bh,.22f) : Vector3.One;
        // A neutral key protects skin and garment color; restrained fill follows the surroundings.
        Vector3 key=Vector3.Lerp(Vector3.One,fill,.18f);
        var palette=new ScenePalette(ch,bg,key,fill,Hsv(bestHue,Chroma(bg)<.055f && Chroma(ch)<.055f?.16f:.52f),character.Count,background.Count);
        var (left,right)=RearLights.Pick(across,subject.Center);
        palette=palette with {Left=left,Right=right};
        return ForMode(palette,mode);
    }
    public static ScenePalette ForMode(ScenePalette palette,ColorMode mode)
    {
        if(!Enum.IsDefined(mode)) throw new ArgumentException("Invalid Auto Color mode.");
        if(mode==ColorMode.SeparateFromBackground) return palette;
        bool colored=Chroma(palette.Background)>.055f;
        float hue=Hue(palette.Background);
        return palette with {
            Key=colored?Hsv(hue,.06f):Vector3.One,
            Fill=colored?Hsv(hue,.25f):Vector3.One,
            Rim=colored?Hsv(hue,.4f):Chroma(palette.Character)>.055f?Hsv(Hue(palette.Character),.22f):Vector3.One
        };
    }
    public static Rig Apply(Rig rig,ScenePalette palette,float strength)
    {
        if(!float.IsFinite(strength) || strength is <0 or >1) throw new ArgumentException("Auto Color strength must be between zero and one.");
        return rig with {Lamps=rig.Lamps.Select(l=>l with {Color=Vector3.Lerp(l.Color,l.Role switch {"Key"=>palette.Key,"Fill"=>palette.Fill,
            // These have their own colors.
            RearLights.LeftRole or RearLights.RightRole or "Background"=>l.Color,_=>palette.Rim},strength)}).ToArray()};
    }
}
