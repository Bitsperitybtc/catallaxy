#nullable enable
using System;
using static System.MathF;

namespace Catallaxy.World;

// Every number of Nyra's kit. To balance her, change something here and
// measure. The rules, the book and the indicators all read from this file.
public static class NightTable
{
    // Three levers for the whole champion.
    public const float Damage=1,Health=1,Speed=1;

    public static SpellRow Row(Art art)=>art switch
    {
        //                     power            reach           width           rest           cost
        Art.Cut=>new(new(16.4f,1.05f),new(6.8f,.16f),new(.34f,.012f),new(26),       10),
        Art.Shade=>new(default,       new(6.8f,.14f),new(.59f),     new(600,-16),  18),
        Art.Hook=>new(new(24,1.6f),   new(8.4f,.16f),new(.42f),     new(540,-16),  16),
        Art.Rift=>new(new(50,3.9f),new(6,.12f),  new(1.8f,.04f), new(1500,-42), 40),
        Art.Dance=>new(new(9.6f,.48f),new(2.9f,.03f),new(1.25f),    new(560,-14),  26),
        Art.Veil=>new(default,        default,      default,        new(900,-20),  24),
        Art.Dark=>new(default,        new(6.5f,.1f),new(3.5f,.07f), new(1260,-30), 32),
        Art.Parry=>new(new(41.6f,3.2f),default,     default,        new(600,-14),  16),
        Art.Steal=>new(new(16,1.2f),  new(4.6f,.08f),new(.6f),      new(720,-16),  18),
        Art.Venom=>new(new(2.9f,.27f),default,      default,        new(720,-16),  18),
        Art.Twin=>new(new(33.6f,3.2f),default,      default,        default,        0),
        _=>new(default,default,default,default,0)
    };
}
// Everything that is not a column of the table above.
public sealed partial class Battle
{
    public const int NightBuffer=14;
    // Blades. A held throw bends at most by Sweep to either side.
    public const int Hands=2,BladeRest=360;
    public const float BladeSpeed=.5f,HomeSpeed=.66f,ReturnShare=.8f,BladeSweep=1.2f,NearThrow=1.4f;
    public static int Bounces(int rank)=>rank>=4?2:1;
    // The shadow. A mirrored one keeps up with everything but a teleport.
    public const float ShadePace=.95f;
    public static float ShadeShare(int rank)=>rank>=10?.8f:.5f+.01f*rank;
    public static int ShadeTime(int rank)=>220+9*rank;
    // The thread: how close to its line a blade or the shadow may be, and how
    // near the pointer has to be to stay there instead of flying on.
    public const float ThreadSpeed=.95f,HaulSpeed=.58f,VaultDepth=3.6f,AnchorSnap=.8f,AnchorStop=1.3f;
    public static float ThreadReach(int rank)=>NightTable.Row(Art.Hook).Reach.At(rank);
    public static float SwingLength(int rank)=>3.9f+.13f*rank;
    // The leap. The circle follows the pointer for MoonAim ticks, then it
    // stands still and everybody has the rest of LeapTime to get out.
    public const int LeapTime=51,LeapRise=8,MoonAim=21;
    public const float MoonTrack=.55f,MoonCore=1.2f;
    // What answers the fall: her lying blades and her shadow, with these
    // shares of its power, up to MoonCap for one opponent.
    public const float CallReach=3.8f,BladeAnswer=.4f,ShadeAnswer=.6f,MoonCap=2,BladeLeap=1.5f,ShadeFall=1.7f;
    // Moon, souls and poison
    public const int FullMoon=3,SoulCap=10,VenomCap=5,VenomBeat=30;
    public const float CoatRange=2.4f;
    public static int PhaseTime(Unit u)=>270+9*u.Build.Rank(Art.Twin);
    public static int CoatTime(int rank)=>300+12*rank;
    // Close quarters
    public const int DanceGap=3;
    public static int DanceHits(int rank)=>5+rank/3;
    public static int ParryTime(int rank)=>26+rank;
    public static int StealTime(int rank)=>100+7*rank;
    public static int StealRest(int rank)=>rank>=7?240:150;
    // Mist and darkness
    public static int VeilTime(int rank)=>180+4*rank;
    public static int DuskTime(int rank)=>210+9*rank;
    public static float DuskRadius(int rank)=>NightTable.Row(Art.Dark).Width.At(rank);

    static float Pride(Unit u)=>1+.015f*u.Souls;
    static float Edge(Unit u,float raw)=>raw*u.Traits.Blade*Pride(u)*NightTable.Damage;
    static float Moon(Unit u,float raw)=>raw*u.Traits.Moon*Pride(u)*NightTable.Damage;
    // The book quotes these, the rules use them. There is no second copy.
    public static float Power(Unit u,Art art)
    {
        if(u.Kind==Kind.Thessa)return MagePower(u,art);
        float raw=NightTable.Row(art).Power.At(u.Build.Rank(art));
        return art is Art.Venom or Art.Twin?Moon(u,raw):Edge(u,raw);
    }
    public static float ReturnPower(Unit u)=>Power(u,Art.Cut)*ReturnShare;
}
