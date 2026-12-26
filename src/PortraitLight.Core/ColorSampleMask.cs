// SPDX-License-Identifier: GPL-3.0-only
// Portrait Light modifications, 2026; release notices updated 2026-12-13.
using System.Numerics;

namespace PortraitLight.Core;

public sealed record SampleSegment(Vector2 Start,Vector2 End,float Radius);
public sealed record ColorSampleMask(ColorRegion? Rectangle,SampleSegment[] Segments,float Aspect=16f/9)
{
    public bool IsUsable => float.IsFinite(Aspect)&&Aspect>0 && (Rectangle?.IsUsable==true || Segments.Any(s=>
        float.IsFinite(s.Start.LengthSquared()+s.End.LengthSquared()+s.Radius)&&s.Radius>0));
    // Where the character stands across the picture, kept away from the borders so both sides have some background.
    public float Center => Math.Clamp(Rectangle is {} r ? (r.Left+r.Right)/2 : Segments.Length==0 ? .5f
        : Segments.Average(s=>Math.Clamp((s.Start.X+s.End.X)/2,0,1)),.2f,.8f);
    public bool Contains(float u,float v,float margin=0)
    {
        if(Rectangle is {} region) return region.Contains(u,v,margin);
        var p=new Vector2(u*Aspect,v);
        foreach(var s in Segments) {
            var a=new Vector2(s.Start.X*Aspect,s.Start.Y);var b=new Vector2(s.End.X*Aspect,s.End.Y);
            var ab=b-a;float t=ab.LengthSquared()>1e-9f?Math.Clamp(Vector2.Dot(p-a,ab)/ab.LengthSquared(),0,1):0;
            if(Vector2.DistanceSquared(p,a+ab*t)<=MathF.Pow(s.Radius+margin,2)) return true;
        }
        return false;
    }
    public static bool Project(Vector3 point,Matrix4x4 viewProjection,out Vector2 uv)
    {
        var clip=Vector4.Transform(new Vector4(point,1),viewProjection);
        uv=default;
        if(!float.IsFinite(clip.LengthSquared()) || clip.W<=.001f) return false;
        uv=new(clip.X/clip.W*.5f+.5f,.5f-clip.Y/clip.W*.5f);
        return true;
    }
}
