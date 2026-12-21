#nullable enable
using System;
using System.Text.Json.Serialization;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.World;

// Durable events are the strikes which have actually changed a watercourse.
// An unfinished exercise and an interrupted fight never become a solved room.
public record Waterworks(long Id,int Chime=0,int West=0,int East=0,int Returned=0)
{
    public int Opened(LakeWay way)=>way switch
    {
        LakeWay.Steps when Chime>0=>Chime+Lake.StairTravel,
        LakeWay.Gallery when West>0 && East>0=>Math.Max(West,East)+Lake.WingTravel,
        LakeWay.Overflow when Returned>0=>Returned+Lake.WindowTravel,
        _=>0
    };
    public bool Flows(LakeWay way,int time)
    {
        int t=Opened(way);
        return t>0 && time>=t;
    }
    public LakeWay Paths(int time)=>
        (Flows(LakeWay.Steps,time)?LakeWay.Steps:0) |
        (Flows(LakeWay.Gallery,time)?LakeWay.Gallery:0) |
        (Flows(LakeWay.Overflow,time)?LakeWay.Overflow:0);
}
public enum LakeKey:byte { None,Descend,Leave,Chime,Paper,Lotus,Porcelain,Rope,Spill,Wheel }
public enum Wake:byte { None,Out,In,Gap,Lane }
public enum Tide:byte { Rest,Fin,Dive,Flood,Ebb,Gills,Lost,Clear }
public readonly record struct Bowl(int Begin=0,int Beat=0,int Missed=0)
{
    [JsonIgnore] public bool Moving=>Begin>0;
    [JsonIgnore] public int Due=>Begin+(Beat==0?Lake.First:Lake.Second);
}
public readonly record struct SongOfIria(Tide Phase,int Actor,int Since,int Until,V Axis,int Turn)
{
    [JsonIgnore] public bool Active=>Phase is >=Tide.Fin and <=Tide.Gills;
}
public record LakeView(Waterworks Water,Bowl West,Bowl East,SongOfIria Iria)
{
    public Bowl Wing(int side)=>side==0?West:East;
    public int Filled(int side)=>side==0?Water.West:Water.East;
    public bool Completed(LakeKey point,Character viewer)=>point switch
    {
        LakeKey.Chime=>Water.Chime>0,LakeKey.Lotus=>Water.West>0,LakeKey.Porcelain=>Water.East>0,
        LakeKey.Paper=>viewer.Memories.Contains(Lake.Fold),LakeKey.Rope=>Water.Returned>0,_=>false
    };
}
public readonly record struct Note(Wake Shape,V Center,V Axis,float Size,float Spread,float Edge,int Begin,int Hit)
{
    public float Fraction(int time)=>Math.Clamp((time-Begin)/(float)Max(1,Hit-Begin),0,1);
    public bool Safe(V at)
    {
        V d=at-Center;
        float len=d.Length();
        if(len>Edge)return false;
        return Shape switch
        {
            Wake.In=>len<=Size,Wake.Out=>len>=Size,
            Wake.Gap=>len>=Size && V.Dot(d,Axis)>=Cos(Spread)*len,
            Wake.Lane=>Abs(d.X*Axis.Y-d.Y*Axis.X)>=Size,
            _=>true
        };
    }
    // A readable point inside the band, also used to draw the on-floor arrow.
    public V Lead(V at)
    {
        V d=at-Center;
        V along=Battle.Normal(d,V.UnitX);
        V normal=new V(-Axis.Y,Axis.X);
        return Center+(Shape switch
        {
            Wake.In=>along*(Size*.48f),
            Wake.Out=>along*(Size+1.93f),
            Wake.Gap=>Axis*(Size+2.17f),
            Wake.Lane=>Axis*V.Dot(Axis,d)+normal*((Size+1.34f)*(V.Dot(d,normal)<0?-1:1)),
            _=>default
        });
    }
}
public static partial class Lake
{
    public const int StairTravel=80,WingTravel=114,WindowTravel=86;
    public const int First=155,Second=135;
    public const string Fold="Der erste Papierfisch",Homecoming="Die zweite Glocke",Victory="Glockenkarpfen";
    public static V Arch=>Bellvale.Mouth-new V(0,1.71f);
    public static readonly LakeKey[] Handles=[LakeKey.Descend,LakeKey.Leave,LakeKey.Chime,LakeKey.Paper,
        LakeKey.Lotus,LakeKey.Porcelain,LakeKey.Rope,LakeKey.Spill,LakeKey.Wheel];
    public static V Point(LakeKey k)=>k switch
    {
        LakeKey.Descend=>Arch,LakeKey.Leave=>Exit,LakeKey.Chime=>Chime,LakeKey.Paper=>Nest,
        LakeKey.Lotus=>West,LakeKey.Porcelain=>East,LakeKey.Rope=>Rope,LakeKey.Spill=>Spill,LakeKey.Wheel=>MillBank,_=>default
    };
    public static string HandleName(LakeKey k)=>k switch
    {
        LakeKey.Descend=>"Gebrochener Zulauf",LakeKey.Leave=>"Schrägschacht",LakeKey.Chime=>"Gartenglocke",
        LakeKey.Paper=>"Nasses Papier",LakeKey.Lotus=>"Lilienschale",LakeKey.Porcelain=>"Porzellanschale",
        LakeKey.Rope=>"Glockenseil",LakeKey.Spill=>"Überlauf",LakeKey.Wheel=>"Zweite Glocke",_=>""
    };
    public static float Reach(LakeKey k)=>k is LakeKey.Descend or LakeKey.Leave or LakeKey.Spill?3.58f:
        k is LakeKey.Lotus or LakeKey.Porcelain?3.12f:2.86f;
    public static bool Near(V at,LakeKey k)=>k!=LakeKey.None && V.DistanceSquared(at,Point(k))<=Reach(k)*Reach(k);
    public static LakeKey NextTo(V at,Trinket worn=Trinket.None)
    {
        if(!Below(at))return worn==Trinket.Bell && Near(at,LakeKey.Wheel)?LakeKey.Wheel:Near(at,LakeKey.Descend)?LakeKey.Descend:LakeKey.None;
        foreach(var k in Handles)if(Near(at,k))return k;
        return LakeKey.None;
    }
    public static bool Available(LakeKey k,LakeView? view,int time)=>k switch
    {
        LakeKey.None=>false,LakeKey.Descend or LakeKey.Wheel=>true,
        LakeKey.Rope=>view?.Water.Flows(LakeWay.Gallery,time)==true && view.Water.Returned==0 && !view.Iria.Active,
        LakeKey.Spill=>view?.Water.Flows(LakeWay.Overflow,time)==true,_=>view!=null
    };
    public static Request Touch(LakeKey k,LakeView? view)=>new(Verb.Dive,k is LakeKey.Descend or LakeKey.Wheel?0:view?.Water.Id??0,(int)k);
    public static string Hint(LakeKey k,LakeView? state,Character d)
    {
        bool done=state?.Completed(k,d)==true;
        return k switch
        {
            LakeKey.Descend or LakeKey.Wheel=>"Zum hängenden See",LakeKey.Leave=>"Zum Quellbruch",
            LakeKey.Chime=>done?"Dem Klang lauschen":"Stufen wecken",
            LakeKey.Paper=>done?"Den Fisch entfalten":"Papier aus dem Wasser heben",
            LakeKey.Lotus=>done?"Wasserlauf prüfen":state?.West.Moving==true?"Dem Ring folgen":"Lilie anschlagen",
            LakeKey.Porcelain=>done?"Wasserlauf prüfen":state?.East.Moving==true?"Die Scherbe suchen":"Porzellan anschlagen",
            LakeKey.Rope=>"Iria rufen",LakeKey.Spill=>"Zur Mühle",_=>""
        };
    }
    public static Note Answer(int wing,Bowl bowl)
    {
        V p=Cup(wing);
        if(!bowl.Moving)return default;
        if(wing==0)return new(bowl.Beat==0?Wake.Out:Wake.In,p,V.Zero,bowl.Beat==0?6.6f:4,0,ChoirRadius,bowl.Begin,bowl.Due);
        float angle=bowl.Beat==0?-.63f:-2.52f;
        return new(Wake.Gap,p,new(Cos(angle),Sin(angle)),2.66f,.783f,ChoirRadius,bowl.Begin,bowl.Due);
    }
    public static string RequestStep(Note n)=>n.Shape switch
    {
        Wake.Out=>"Hinaus zum Rand",Wake.In=>"Zurück in die Mitte",Wake.Gap=>"In die offene Scherbe",Wake.Lane=>"Seitlich aus der Bahn",_=>""
    };
}
