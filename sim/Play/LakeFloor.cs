#nullable enable
using System;
using System.Collections.Generic;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.World;

[Flags] public enum LakeWay:byte { Dry=0,Steps=1,Gallery=2,Overflow=4,All=Steps|Gallery|Overflow }
public enum Basin:byte { Shaft,Garden,Hidden,Landing,Lotus,Porcelain,Gallery,Vault,Overflow }
public readonly record struct LakePatch(Basin Room,V A,V B,float Start,float End,LakeWay Way)
{
    public float Clearance(V p)
    {
        V d=B-A;float length=d.LengthSquared();
        float t=length<.0001f?0:Math.Clamp(V.Dot(p-A,d)/length,0,1);
        return Start+(End-Start)*t-V.Distance(p,A+t*d);
    }
}
public readonly record struct LakePillar(V At,float Radius);
public static partial class Lake
{
    // Geometry is surveyed in a local drawing. Only these two functions
    // know which direction leads back to the daylight sheet.
    public const float Level=-326;
    public static bool Below(V p)=>p.Y< -180;
    public static bool Surface(V p)=>p.Y is >=-180 and <120;
    public static V At(float x,float z)=>new(x,z+Level);
    public static V Plan(V p)=>new(p.X,p.Y-Level);
    public static readonly V Exit=At(.04f,83.17f),Landing=At(-.23f,78.4f),
        Porch=At(-5.3f,62.2f),Chime=At(-1.72f,47.51f),Iris=At(24,36),
        Fall=At(-29.5f,43.04f),Nest=At(-35.31f,35.81f),Crossing=At(0,16.3f),
        West=At(-33,-6),East=At(33,-6),Junction=At(0,-29),
        Sill=At(0,-39.4f),Seat=At(0,-45.3f),Pool=At(0,-65),Rope=At(0,-54.2f),
        Spill=At(1,-91.5f),Watch=At(-8.37f,-27.92f);
    public const float ChoirRadius=12.8f,Radius=16.48f;
    public static V Cup(int wing)=>wing==0?West:East;
    public static V UpperStep=>At(0,42.84f);
    public static V LowerStep=>At(0,21.8f);
    public static V GardenLip=>At(0,9.78f);
    public static V HallLip=>At(0,-23.55f);
    public static V MillBank=>new(-11.33f,-2.61f);
    public static readonly LakePatch[] Platforms=Survey();
    public static readonly LakePillar[] Piers=Supports();
    public static readonly V[] Track=[
        Landing,Porch,Chime,At(12,46),Iris,At(19,24),Crossing,At(-17,11),West,At(-23,-24),Junction,
        At(22,-26),East,At(20,9),Crossing
    ];
    // One description feeds the floor mesh, chart, line of sight, dash
    // endpoints and pointer routes. Numeric notch positions stay on this sheet.
    static LakePatch[] Survey()
    {
        List<LakePatch> broad=[];
        void Room(Basin b,V p,float radius,LakeWay door=LakeWay.Dry)=>broad.Add(new(b,p,p,radius,radius,door));
        void Path(Basin b,LakeWay door,params (V P,float Width)[] line)
        {
            for(int i=1;i<line.Length;i++)broad.Add(new(b,line[i-1].P,line[i].P,line[i-1].Width,line[i].Width,door));
        }
        const LakeWay dry=LakeWay.Dry;
        // The shaft looks straight down the old axis for a few steps.
        // A left hand bend delays the first full view of the garden.
        Room(Basin.Shaft,At(.12f,80.8f),5.24f);
        Path(Basin.Shaft,dry,(At(.13f,80),3.97f),(At(.33f,72.58f),3.24f),
            (At(-4.42f,66.1f),2.72f),(Porch,4.52f),(At(-5.61f,56.9f),2.7f),(At(-1.2f,49.34f),4.09f));
        Room(Basin.Shaft,At(-8.57f,63.68f),3.33f);
        Room(Basin.Garden,At(-.84f,47.69f),7.69f);
        Path(Basin.Garden,dry,(At(2.43f,47.26f),3.615f),(At(11.9f,46),2.3f),
            (At(20.3f,42.4f),3.69f),(Iris,5.51f),(At(22.7f,30.23f),3.17f),
            (At(18,23.5f),4.13f),(At(10.24f,20.36f),2.34f),(Crossing,4.18f));
        Room(Basin.Garden,Iris,7.36f);
        Room(Basin.Garden,At(31.3f,35.1f),4.19f);
        Room(Basin.Garden,At(18.14f,23.58f),5.91f);
        // The steps rest under the water between two permanent abutments.
        Path(Basin.Garden,LakeWay.Steps,(UpperStep,2.351f),(At(.86f,32.72f),1.94f),(LowerStep,2.38f));
        Path(Basin.Hidden,dry,(At(-4,48.2f),3.18f),(At(-13.1f,51.58f),2.18f),(At(-21.92f,50.22f),3.41f),
             (Fall,2.18f),(Nest,2.76f));
        Room(Basin.Hidden,At(-21.57f,49.45f),5.18f);
        Room(Basin.Hidden,Nest,5.83f);
        Room(Basin.Landing,Crossing,8.17f);
        Room(Basin.Landing,At(.63f,10.92f),4.19f);
        Path(Basin.Lotus,dry,(At(-4,16),4.03f),(At(-13.97f,12.4f),2.46f),
            (At(-22.8f,8.8f),4.91f),(At(-29,4.3f),3.58f),(West,4.2f));
        Room(Basin.Lotus,West,ChoirRadius);
        Room(Basin.Lotus,At(-44.1f,-8.32f),4.71f);
        Path(Basin.Lotus,dry,(West,5.1f),(At(-31,-17.16f),3.58f),(At(-23.74f,-24.31f),3.54f),
            (At(-16.46f,-26.4f),2.66f),(At(-7.51f,-27.9f),3.18f),(Junction,3.8f));
        Room(Basin.Lotus,At(-23.13f,-24.76f),5.03f);
        Path(Basin.Porcelain,dry,(At(4,16.17f),3.65f),(At(14.74f,14.61f),2.74f),
            (At(21,8.9f),3.92f),(At(26.19f,8.477f),2.951f),(At(32.4f,3.19f),3.47f),(East,4.6f));
        Room(Basin.Porcelain,At(21.3f,9.41f),4.69f);
        Room(Basin.Porcelain,East,ChoirRadius);
        Room(Basin.Porcelain,At(43.86f,-3.16f),4.59f);
        Path(Basin.Porcelain,dry,(East,4.74f),(At(29.26f,-16),4.13f),(At(28.64f,-22.57f),3.419f),
            (At(20.12f,-27.43f),4.21f),(At(10.37f,-27.04f),2.54f),(Junction,3.76f));
        Room(Basin.Porcelain,At(19.49f,-27.91f),5.46f);
        Room(Basin.Gallery,Junction,8.13f);
        Room(Basin.Gallery,Watch,4.24f);
        Path(Basin.Gallery,LakeWay.Gallery,(GardenLip,2.54f),(At(0,-8),2.621f),(HallLip,2.61f));
        Room(Basin.Gallery,At(0,-6),4.36f,LakeWay.Gallery);
        Path(Basin.Gallery,LakeWay.Gallery,(Junction,4.77f),(Sill,3.571f),(Seat,4.12f),(Rope,4.66f));
        Room(Basin.Gallery,Seat,5.46f,LakeWay.Gallery);
        Room(Basin.Vault,Pool,Radius,LakeWay.Gallery);
        Path(Basin.Overflow,LakeWay.Overflow,(At(0,-77),3.73f),(At(0,-84),2.78f),(Spill,4.81f));
        Room(Basin.Overflow,Spill,6.37f,LakeWay.Overflow);
        return broad.ToArray();
    }
    static LakePillar[] Supports()
    {
        List<LakePillar> piers=[];
        foreach(int s in new[]{-1,1})
        {
            piers.Add(new(At(s*3.92f,78.71f),.813f));
            piers.Add(new(At(s*3.22f-4.98f,61.1f),.774f));
            piers.Add(new(At(s*3.54f,42.54f),.835f));
            piers.Add(new(At(s*4.34f,21.1f),.925f));
            piers.Add(new(At(s*5.61f,13.55f),.997f));
            piers.Add(new(At(s*6.11f,-27.02f),1.08f));
            piers.Add(new(At(s*3.71f,-34.16f),.818f));
            piers.Add(new(At(s*3.02f,-42.81f),.775f));
            piers.Add(new(At(s*3.41f,-48.42f),.768f));
            piers.Add(new(At(s*2.85f,-85.91f),.639f));
        }
        piers.Add(new(At(-23.18f,46.19f),.924f));
        piers.Add(new(At(-32.8f,34.87f),.813f));
        piers.Add(new(At(21.65f,23.67f),.723f));
        piers.Add(new(At(24.67f,39.84f),.882f));
        piers.Add(new(At(21,32.41f),.795f));
        piers.Add(new(At(28.33f,32.84f),.706f));
        return piers.ToArray();
    }
}
