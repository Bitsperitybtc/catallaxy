#nullable enable
using System;
using static System.MathF;

namespace Catallaxy.World;

// A value on the sheet: what it starts from and what every rank adds.
public readonly record struct Grow(float Base,float Step=0)
{
    public float At(int rank)=>Base+Step*rank;
}
// One line per spell. Rest is in ticks, distances are in metres.
public sealed record SpellRow(Grow Power,Grow Reach,Grow Width,Grow Rest,int Cost);

// Every number of Thessa's kit. To balance her, change something here and
// measure. The rules, the book and the indicators all read from this file.
public static class MageTable
{
    // Three levers for the whole champion.
    public const float Damage=1,Health=1,Speed=1;

    public static SpellRow Row(Art art)=>art switch
    {
        //                      power          reach        width         rest           cost
        Art.Ember=>new(new(49,2.4f),new(9,.1f),  new(.32f,.01f),new(88,-2),    13),
        Art.Flood=>new(new(50,2.6f),new(7,.1f),  new(1.45f,.03f),new(390,-11), 18),
        Art.Rock=>new(new(48,2.4f), new(7,.08f), new(1.3f),     new(470,-13),  20),
        Art.Concord=>new(new(150,9),new(9.2f,.08f),new(3.4f,.07f),new(1560,-36),50),
        Art.Orbs=>new(new(15,.7f),  new(7.4f,.08f),new(.6f),    new(22),        8),
        Art.Gale=>new(default,      new(4.2f,.1f),new(.5f),     new(640,-16),  16),
        Art.Spring=>new(new(74,8),  new(7.4f,.08f),new(1.35f),  new(640,-14),  22),
        Art.Bulwark=>new(default,   new(7,.1f),  new(1.9f,.08f),new(560,-14),  20),
        Art.Blaze=>new(new(6,.5f),  new(7,.1f),  new(2,.08f),   new(600,-14),  22),
        Art.Bolt=>new(new(44,2.8f), new(8,.1f),  new(1.4f),     new(400,-10),  18),
        Art.Vortex=>new(new(7,.5f), new(7.5f,.1f),new(2.6f,.05f),new(900,-20), 28),
        Art.Shell=>new(default,     new(6.5f,.1f),new(.9f),     new(1200,-32), 30),
        _=>new(default,default,default,default,0)
    };
}
// Everything that is not a column of the table above.
public sealed partial class Battle
{
    // Holding a key
    public const int TapTime=11,FullCharge=48,PerfectTime=9;
    public const float LanceForce=2.1f,PromptForce=1.18f,EagerCharge=.6f;
    // Fire
    public const int SearTime=180;
    public const float EmberSpeed=.42f,StoneLoad=.28f,StoneLance=.06f;
    // Water. Somebody has to be wet for SoakTime before wind can freeze them.
    public const int WetTime=240,ChillTime=150,FreezeTime=60,SoakTime=24,JetDelay=24,JetLift=34;
    public const float JetRadius=1.15f,ThawForce=1.3f;
    // Stone
    public const int StoneDelay=22,SlamTime=36,GirdTime=600;
    public const float RollSpeed=.34f,StoneRadius=.8f,StoneHit=1.3f,RollForce=1.3f,ShardForce=.5f,GirdReach=1.25f,SunderReach=2.6f,SunderPush=2.3f,GirdWall=.25f;
    public static float GirdGuard(int rank)=>60+6*rank;
    public static int GirdLimit(int rank)=>rank>=10?6:rank>=4?5:4;
    public static int StoneLimit(int rank)=>rank>=10?3:rank>=4?2:1;
    // Wind
    public const int GaleWindow=130,GustRest=216;
    public const float GustReach=3.7f,GustArc=.95f,GustStep=3.3f;
    // Lightning: how long it flies, how long it stays, how far it leaps.
    public const int LeapTicks=9,StayTicks=15,ShockDelay=24,ShockHold=24,PoolHold=30;
    public const float LeapReach=5.4f,PassForce=.3f,SideForce=.6f;
    public static int Leaps(int rank)=>rank>=4?6:3;
    public static float ShockRadius(bool stone,bool self)=>self?2.5f:stone?1.9f:1.4f;
    // Orbs
    public const int OrbLimit=5,VolleyGap=6,WishTime=90,BrushRest=30;
    public const float OrbSpeed=.46f,OrbLeap=5,WishRange=8,BrushReach=1.55f,BrushForce=.45f,SipHeal=.03f,SipShield=.05f;
    // The chord. Shares of its power: the bare gust, every element that
    // touches somebody, the comet that comes for CometKinds of them, the echo.
    public const int ConcordTime=72,CometKinds=3,EchoTime=42;
    public const float ConcordCore=1.6f,ChordGust=.35f,ChordVoice=.33f,ChordComet=.25f,ChordCap=1.4f,ChordEcho=.4f,ChordPull=.034f;

    static float Cell(Grow g,Unit u,Art art)=>g.At(u.Build.Rank(art));
    static float SpellPower(Unit u,Art art,float raw)=>raw*u.Traits.Moon*MageTable.Damage*ElementBook.Skill(u.Build,ElementBook.Of(art));
    // The book quotes these, the rules use them.
    public static float MagePower(Unit u,Art art)
    {
        float raw=Cell(MageTable.Row(art).Power,u,art);
        return art switch
        {
            Art.Concord or Art.Orbs=>raw*u.Traits.Moon*MageTable.Damage,
            Art.Spring=>raw*(1+(u.Traits.Moon-1)*.5f)*ElementBook.Skill(u.Build,Element.Water),
            _=>SpellPower(u,art,raw)
        };
    }
    public static float WallHealth(Unit u,Art art)=>(110+14*u.Build.Rank(art))*(1+u.Build.Value(Stat.Str)*.006f)*(1+.03f*u.Build.Rank(Art.Stone));
    public static float WallHalf(int rank)=>MageTable.Row(Art.Bulwark).Width.At(rank);
    public static float BlazeHalf(int rank)=>MageTable.Row(Art.Blaze).Width.At(rank);
    public static int BlazeTime(int rank)=>(rank>=4?360:240)+8*rank;
    public static int VortexTime(int rank)=>90+4*rank;
    public static float VortexRadius(int rank)=>(rank>=4?.5f:0)+MageTable.Row(Art.Vortex).Width.At(rank);
    public static int ShellTime(int rank)=>80+3*rank;
    public static float BlastRadius(int rank)=>1.1f+.04f*rank;
    public static float PoolRadius(int rank)=>MageTable.Row(Art.Flood).Width.At(rank);
    public static float LanceReach(int rank)=>17.5f+.2f*rank+(rank>=10?1.5f:0);
    public static int StoneTime(Unit u)=>(u.Build.Rank(Art.Stone)>=5?900:600)+20*u.Build.Rank(Art.Stone);
    public static int EssenceTime(Unit u,Element e)=>e switch
    {
        Element.Water=>300+12*u.Build.Rank(Art.Tide),Element.Air=>190+6*u.Build.Rank(Art.Breeze),_=>190+8*u.Build.Rank(Art.Stone)
    };
}
