#nullable enable
using System;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.World;
public enum Ward:byte { City, Orchard, Source, Reeds, Ferns }
public readonly record struct Entrance(Ward Ward,string Name,V At,V Outward,float Span)
{
    public V Tangent=>new(-Outward.Y,Outward.X);
    public bool Passage(V p)
    {
        var v=p-At;
        return Abs(V.Dot(v,Outward))<2.1f && Abs(V.Dot(v,Tangent))<=Span;
    }
}
public readonly record struct Tower(V Center,float Radius);

// One horizontal ground plane from the cider mill to the old forest.
// No teleport or world boundary while crossing to the eastern trail.
public static partial class Bellvale
{
    public const float Join=170;
    public const int East=30,West=-31,North=-28,South=27;
    public static readonly V Press=new(-107,-6),Mouth=new(8,-91),Jetty=new(13,86);
    public static readonly Entrance[] Gates=[
        new(Ward.Orchard,"Apfeltor",new(West,0),-V.UnitX,2.88f),
        new(Ward.Source,"Quelltor",new(0,North),-V.UnitY,2.84f),
        new(Ward.Reeds,"Kranichtor",new(0,South),V.UnitY,2.84f),
        new(Ward.Ferns,"Farntor",Province.OnRoad(East),V.UnitX,3.04f)
    ];
    // Clockwise, with the middle of every second segment open.
    public static readonly V[] Corners=[
        new(-22,North),new(21,North),new(East,-19),new(East,18),
        new(21,South),new(-22,South),new(West,18),new(West,-19)
    ];
    public static readonly Tower[] Towers=MakeTowers();
    static Tower[] MakeTowers()
    {
        Tower[] batch=new Tower[16];
        for(int i=0;i<8;i++)batch[i]=new(Corners[i],1.54f);
        int n=8;
        foreach(var gate in Gates)
        for(int side=-1;side<=1;side+=2)
            batch[n++]=new(gate.At+gate.Tangent*(gate.Span+1.52f)*side,1.52f);
        return batch;
    }

    // Signed octagon. Width includes room for the actor's shoulders.
    public static float WallDistance(V p)
    {
        float x=Max(West-p.X,p.X-East),y=Max(North-p.Y,p.Y-South);
        return Max(Max(x,y),(x+y+9)*.70710678f);
    }
    public static bool Rampart(V p)
    {
        float d=Abs(WallDistance(p));
        if(d>1.63f)return false;
        if(d<.89f)
        {
            foreach(var g in Gates)if(g.Passage(p))return false;
            return true;
        }
        foreach(var post in Towers)
            if(V.DistanceSquared(post.Center,p)<post.Radius*post.Radius)return true;
        return false;
    }
    public static Ward Part(V p)
    {
        if(WallDistance(p)<=0 || p.X is >=30 and <35 && Abs(p.Y-1)<3.05f)return Ward.City;
        if(p.X< -31 && Abs(p.Y)<-p.X*.86f+6)return Ward.Orchard;
        if(p.Y<North && p.X< -p.Y*.69f+16)return Ward.Source;
        if(p.Y>South && p.X<p.Y*.72f+23)return Ward.Reeds;
        return Ward.Ferns;
    }
    public static string Name(Ward w)=>w switch {
        Ward.City=>"Brückenhain",Ward.Orchard=>"Apfelstieg",Ward.Source=>"Quellbruch",
        Ward.Reeds=>"Seidenschilf",_=>"Farnlichtung"
    };

    // The shore breaks into coves along the south side. The two vertices
    // at Join are the actual banks of the existing road through the forest.
    public static readonly Contour Outline=new(
        new(-129,-31),new(-119,-45),new(-122,-55),new(-107,-67),new(-86,-68),
        new(-78,-83),new(-65,-82),new(-55,-96),new(-39,-104),new(-22,-100),
        new(-16,-107),new(5,-105),new(18,-109),new(32,-103),new(37,-94),new(55,-92),
        new(73,-85),new(79,-72),new(96,-68),new(104,-54),new(119,-55),
        new(132,-45),new(152,-44),new(158,-28),new(168,-25),
        Province.OnRoad(Join,-Province.Margin(Join)),Province.OnRoad(Join,Province.Margin(Join)),
        new(154,49),new(147,42),new(130,53),new(113,64),new(94,61),new(84,74),
        new(72,73),new(65,84),new(52,88),new(41,81),new(33,90),new(25,84),
        new(16,87),new(9,88),new(2,81),new(-12,89),new(-19,83),new(-27,96),
        new(-35,94),new(-43,83),new(-57,88),new(-70,83),new(-76,70),new(-90,66),
        new(-92,57),new(-110,55),new(-119,37),new(-115,24),new(-126,16),
        new(-130,2),new(-125,-16));
    public static readonly Seam Forest=new("old-road","bellvale","pines",new(Join-3,Province.Trail(Join)),Province.OnRoad(Join+3));
    public static bool Bounds(V p)=>Province.Atlas.At(p)!=null;

    static Crossing Brook(string id,float y,float width,float length=5.8f)=>new(id,new(Province.River(y),y),length,width);
    static Crossing Ford(string id,float y)=>new(id,new(36,y),6.2f,1.82f);
    public static readonly Crossing[] Bridges=[
        Brook("market",0,1.77f,5.86f),Brook("south-bank",10,1.34f,5.2f),
        Ford("otters",Province.Trail(36)),new("willow",Province.OnRoad(129),8.36f,2.42f),
        Brook("gauge",-16.3f,1.42f),Brook("spring",-60,1.72f),
        Brook("reed",59,1.68f),Ford("ruins",-61),Ford("waterwheel",54)
    ];
    public static bool OnBridge(V p)
    {
        foreach(var b in Bridges)
            if(Abs(b.At.X-p.X)<b.Length*.5f && Abs(b.At.Y-p.Y)<=b.HalfWidth)return true;
        return false;
    }
    public static readonly LandmarkPin[] Places=[
        new("windrose","Brückenhain",new(0,0)),
        new("cider","Alte Kelter",Press),new("arch","Gebrochener Zulauf",Mouth),
        new("boat","Kranichkai",Jetty),new("spring","Weiße Kaskaden",new(-34,-78)),
        new("pollen","Honigterrassen",new(-77,-41)),new("harvest","Langes Feld",new(-84,33)),
        new("isle","Blüteninsel",Lily),new("wreck","Halbes Rad",Wreck),
        new("bell","Scherbenhof",new(51,-59)),new("log","Hohlstamm",new(88,38)),
        new("sill","Wurzelbruch",Sill(-1)),new("fern","Farnlichtung",Province.Place(Stone.Meadow).At),
        new("willow","Weidenkönig",Province.Willow),new("tide","Gezeitenschrein",Province.Place(Stone.Shrine).At),
        new("roots","Zum Flüsterforst",Forest.A)
    ];
}
