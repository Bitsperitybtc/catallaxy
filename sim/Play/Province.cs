#nullable enable
using System;
using System.Collections.Generic;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.World;
public enum Region:byte { Town,Meadow,Pines,Ridge,Foundry,Keep,Lake }
public readonly record struct Landmark(Stone Id,string Name,V At,Region Region);
public readonly record struct SpanSite(V Left,V Right,string Name);
public readonly record struct Barrier(V Center,V Half)
{
    public bool Contains(V p)=>Abs(p.X-Center.X)<Half.X && Abs(p.Y-Center.Y)<Half.Y;
    public bool Cuts(V from,V to)
    {
        V d=to-from,a=from-Center;float enter=0,leave=1;
        for(int i=0;i<2;i++)
        {
            if(Abs(d[i])<1e-6f){if(Abs(a[i])>=Half[i])return false;continue;}
            float p=(-Half[i]-a[i])/d[i],q=(Half[i]-a[i])/d[i];
            enter=Max(enter,Min(p,q));leave=Min(leave,Max(p,q));
        }
        return enter<leave;
    }
    public static bool Any(Barrier[] walls,V p)
    {
        foreach(var wall in walls)if(wall.Contains(p))return true;
        return false;
    }
    public static bool Blocks(Barrier[] walls,V from,V to)
    {
        foreach(var wall in walls)if(wall.Cuts(from,to))return true;
        return false;
    }
}

// Distances in metres. Renderer, input preview, local prediction and authority
// all use the same geography. Permanent crossings never require a particular kit.
public sealed partial class Province : IGround
{
    public const float End=1178;
    public readonly LandAtlas Surface;
    public Province():this(Atlas){}
    public Province(LandAtlas surface)=>Surface=surface;
    public WarMode Arena;
    public Access Doors;
    public LakeWay LakePaths;
    public bool CanStand(V p)
    {
        if(Lake.Below(p))return Lake.FloorAt(p,LakePaths);
        if(Lake.Surface(p))return Surface.Open(p);
        if(p.Y<300 || p.Y>462)return Open(p);
        float x=Abs(p.X),z=Abs(p.Y-War.Center.Y);
        return Arena switch {
            WarMode.Siege=>Citadel.Floor(p-War.Center,Doors),
            WarMode.Duel=>Court.Floor(p-War.Center),
            WarMode.Bridge=>x<=22 && z<=10 && (x>=4.37f || z<=5.2f),
            _=>Open(p)
        };
    }
    public static float Trail(float x)
    {
        if(x<26)return 0;
        if(x<116)return 2.4f*Sin((x-26)*.095f);
        if(x<170)return 1.84f+.23f*(x-116);
        float q=x-170;
        return 14.26f+8.1f*Sin(q*.059f)+12*Sin(q*.023f);
    }
    public static V OnRoad(float x,float side=0)=>new(x,Trail(x)+side);
    public static readonly Landmark[] Places=[
        new(Stone.Town,"Brückenhain",new(0,0),Region.Town),
        new(Stone.Meadow,"Farnlichtung",OnRoad(68),Region.Meadow),
        new(Stone.Shrine,"Schrein der Gezeiten",new(155,-18),Region.Meadow),
        new(Stone.Pines,"Flüsterforst",OnRoad(290),Region.Pines),
        new(Stone.Quarry,"Krähenpass",OnRoad(597),Region.Ridge),
        new(Stone.Ridge,"Schiefergrat",OnRoad(1101),Region.Ridge),
        new(Stone.Foundry,"Versunkene Gießerei",new(0,190),Region.Foundry),
        new(Stone.Keep,"Grauwacht",new(0,360),Region.Keep)
    ];
    public static readonly SpanSite[] Crossings=[
        new(new(124,-7),new(134,-7),"Weidenpfad"),
        new(new(124,-20),new(134,-20),"Schreinpfad"),
        new(OnRoad(798,12),OnRoad(810,12),"Schieferbruch")
    ];
    public static Barrier[] Homes=>Bellhouse.Footprints;
    public static readonly V Mill=new(-10,-5);
    public static readonly V Gate=new(12,-5.7f);
    public static readonly V Willow=new(154,-6);
    public static readonly V TrailHead=new(24,0);
    public static readonly V Sluice=OnRoad(484,9);
    public static readonly V[] Posts=[new(49,-4),new(66,6),new(96,-3),new(148,-9)];

    public static string Name(V at)=>Lake.Below(at)?Lake.Name(Lake.RoomAt(at)):at.Y<120 && at.X<Bellvale.Join?Bellvale.Name(Bellvale.Part(at)):Name(Zone(at));
    public static string Name(Region region)=>region switch {
        Region.Town=>"Brückenhain",Region.Meadow=>"Farnlichtung",Region.Pines=>"Flüsterforst",
        Region.Ridge=>"Schiefergrat",Region.Foundry=>"Versunkene Gießerei",Region.Lake=>"Der hängende See",_=>"Grauwacht"
    };
    public static Landmark Place(Stone stone)=>Places[(int)stone];
    public static Region Zone(V at)=>Lake.Below(at)?Region.Lake:at.Y>300?Region.Keep:at.Y>120?Region.Foundry:at.X switch {
        <35 when Bellvale.Part(at)==Ward.City=>Region.Town,<200=>Region.Meadow,<553=>Region.Pines,_=>Region.Ridge
    };
    public static float River(float y)=>Abs(y)<=29?-7.4f+Sin(y*.26f)*.74f:Bellvale.Bank(y).X;
    public static bool Water(V p)=>Lake.Surface(p) && Bellvale.Flooded(p);
    public static bool Chasm(V p)=>Lake.Surface(p) &&
        (Abs(p.X-129)<3.05f && !Bellvale.OnBridge(p) ||
         Abs(p.X-804)<4.25f && Abs(p.Y-Trail(804))>2.5f);
    public static float Margin(float x)=>x<172?31:23+5*Sin(x*.027f);

    public static bool Open(V p)
    {
        if(!float.IsFinite(p.X) || !float.IsFinite(p.Y))return false;
        if(Lake.Below(p))return Lake.FloorAt(p,LakeWay.All);
        if(p.Y>462)return Citadel.Floor(p-Citadel.Peace,Access.All);
        if(p.Y>300)return Abs(p.X)<=92 && Abs(p.Y-360)<=48;
        if(p.Y>120)return Foundry.Floor(p);
        return Atlas.Open(p);
    }
    public static bool Refuge(V p)
    {
        if(Zone(p)==Region.Town || Bellhouse.HouseAt(p)!=null || p.Y>462 && V.DistanceSquared(p,Citadel.Door+Citadel.Peace)<36)return true;
        if(p.Y>120)return false;
        foreach(var place in Places)
            if(V.DistanceSquared(p,place.At)<=6*6)return true;
        return false;
    }
    public static bool StoneEnabled(Stone s)=>s is >=Stone.Town and <=Stone.Ridge;
    public static int ClosestSpan(V p,float distance=3.1f)
    {
        for(int i=0;i<Crossings.Length;i++)
            if(Min(V.Distance(Crossings[i].Left,p),V.Distance(Crossings[i].Right,p))<=distance)return i;
        return -1;
    }

    public bool CanLand(Unit u,V place)
    {
        if(Arena==WarMode.Siege && place.Y is >300 and <462 &&
           (u.Side==War.West && place.X>64 || u.Side==War.East && place.X< -64))return false;
        return CanStand(place);
    }
    public bool Deep(V p)=>Water(p) && !CanStand(p);
    const float Bank=.75f;
    public bool Damp(V p)=>Arena==WarMode.Duel && p.Y is >300 and <462?Court.Damp(p-War.Center):Lake.Surface(p) && (Water(p) || Water(p+new V(Bank,0)) || Water(p-new V(Bank,0)) || Water(p+new V(0,Bank)) || Water(p-new V(0,Bank)));
    public bool Solid(V p)=>!CanStand(p) && (Arena!=WarMode.Peace && p.Y is >300 and <462 || !Water(p) && !Chasm(p));
    // Leaps stay out of the keep, the drowned halls and the foundry. Their
    // doors are the game there.
    public bool Vault(Unit u,V from,V to)=>CanLand(u,to) && !Lake.Below(from) && !Lake.Below(to) && Chart.SamePage(from,to) &&
        !(Max(from.Y,to.Y)>120 && Arena is WarMode.Peace or WarMode.Siege);
    public V Path(Unit u,V from,V to)
    {
        if(Arena==WarMode.Siege && from.Y is >300 and <462)
        {
            if(u.Side==War.West)to.X=Min(to.X,64);
            else if(u.Side==War.East)to.X=Max(to.X,-64);
        }
        var delta=to-from;
        float len=delta.LengthSquared();
        if(len>25*25 || !float.IsFinite(len))return from;
        int n=Math.Max(1,(int)Ceiling(Sqrt(len)/.25f));
        V p=from;
        var step=delta/n;
        for(int i=0;i<n;i++)
        {
            var next=p+step;
            if(CanStand(next))p=next;
            else if(CanStand(new(next.X,p.Y)))p.X=next.X;
            else if(CanStand(new(p.X,next.Y)))p.Y=next.Y;
            else break;
        }
        return p;
    }
    public bool Visible(V from,V to)
    {
        if(Abs(from.Y-to.Y)>114)return false;
        if(!Chart.SamePage(from,to))return false;
        if(Lake.Below(from))return Lake.Sight(from,to,LakePaths);
        if(from.Y>462)return Citadel.Clear(from-Citadel.Peace,to-Citadel.Peace,Access.All);
        if(from.Y>300 && Arena==WarMode.Siege)return Citadel.Clear(from-War.Center,to-War.Center,Doors);
        if(from.Y>300 && Arena==WarMode.Duel)return !Barrier.Blocks(Court.Walls,from-War.Center,to-War.Center);
        if(from.Y>120)return true;
        if(Max(from.X,to.X)>321)
        {
            foreach(var rock in Outcrops)
                if(rock.X>=Min(from.X,to.X)-1.2f && rock.X<=Max(from.X,to.X)+1.2f &&
                    Battle.LineDistance(rock,from,to)<1.17f)return false;
        }
        if(Bellvale.Occluded(from,to))return false;
        if(Min(from.X,to.X)>88)return true;
        if(Min(from.X,to.X)<33 && Max(from.X,to.X)>-34 &&
           Max(from.Y,to.Y)>-31 && Min(from.Y,to.Y)<30)
        {
            int steps=(int)Ceiling(Min(300,V.Distance(from,to))/.27f);
            for(int i=1;i<steps;i++)if(Bellvale.Rampart(V.Lerp(from,to,i/(float)steps)))return false;
        }
        foreach(var home in Bellhouse.All)if(home.Cuts(from,to))return false;
        return true;
    }
    public const float PostRangeSquared=.64f;
    public bool Hook(V at,out V anchor)=>Hook(at,at,out anchor);
    public bool Hook(V from,V to,out V anchor)=>Reach.FirstPost(Posts,PostRangeSquared,from,to,out anchor);
}
