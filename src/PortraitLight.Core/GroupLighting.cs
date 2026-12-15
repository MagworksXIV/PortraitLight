// SPDX-License-Identifier: GPL-3.0-only
// Portrait Light modifications, 2026; release notices updated 2026-12-13.
using System.Numerics;

namespace PortraitLight.Core;

public static class GroupLighting
{
    public const int MaximumSubjects=8;
    public static Rig Calculate(IReadOnlyList<Subject> subjects,Vector3 camera,Vector3 cameraUp,Settings settings)
    {
        if(subjects.Count is <1 or >MaximumSubjects) throw new ArgumentException($"Choose 1–{MaximumSubjects} group members.");
        if(subjects.Count==1) return Lighting.Calculate(subjects[0],camera,cameraUp,settings);
        // Validate every member, including members other than the primary orientation reference.
        foreach(var s in subjects) _=Lighting.Calculate(s,camera,cameraUp,settings);
        var head=subjects.Aggregate(Vector3.Zero,(sum,s)=>sum+s.Head)/subjects.Count;
        var body=subjects.Aggregate(Vector3.Zero,(sum,s)=>sum+s.Body)/subjects.Count;
        float size=Math.Max(subjects.Max(s=>s.Size),subjects.Max(s=>Vector3.Distance(s.Head,head)+s.Size*.5f)*2);
        var rig=Lighting.Calculate(new Subject(head,subjects[0].Rotation,body,size){HasFace=subjects.All(x=>x.HasFace)},camera,cameraUp,settings);
        // The shared rig must reach every head/body, without multiplying intensity by group size.
        return rig with {Lamps=rig.Lamps.Select(l=>l with {Range=Math.Max(l.Range,subjects.Max(s=>
            Math.Max(Vector3.Distance(l.Position,s.Head),Vector3.Distance(l.Position,s.Body))+s.Size*.5f))}).ToArray()};
    }
}
