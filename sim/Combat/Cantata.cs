#nullable enable
using System;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.World;
public sealed partial class Battle
{
    public const int BeatPeriod=48,GoldLength=15,ConductLock=9,ConductStart=24;
    public const int FlowerLife=178,ReturnWindow=157;
    public const float FlowerRadius=2.38f,FlowerCenter=1.19f,BellWidth=1.06f,ConductRange=1.85f;
    public const float NoteSpeed=.402f,NoteReach=9.7f;

    // Sera can keep the earlier, broad +26 bonus by waiting for a breath.
    // Landing on a short accented beat also grants a step of extra speed.
    public static bool Singing(Unit u,int now)=>u.BeatEnd>0 && now>=u.QuietUntil && now<=u.BeatEnd;
    public static bool OnBeat(Unit u,int now)=>Singing(u,now) && (now-u.QuietUntil)%BeatPeriod<GoldLength;
    public static int BeatIn(Unit u,int now)
    {
        if(u.BeatEnd==0 || now>u.BeatEnd)return -1;
        if(now<u.QuietUntil)return u.QuietUntil-now;
        int n=(now-u.QuietUntil)%BeatPeriod;
        if(n<GoldLength)return 0;
        return now+BeatPeriod-n<=u.BeatEnd?BeatPeriod-n:-1;
    }

    public static int ChorusInterval(Unit u)=>u.Build.A==4?61:42;
    public static int NextPulse(Unit u,int now)
    {
        var a=u.Action;
        if(u.Kind!=Kind.Sera || a.Slot!=Slot.R || !u.Alive || now>=a.End)return 0;
        int t=a.Impact;
        while(t<now)t+=ChorusInterval(u);
        return t<a.End?t:0;
    }
    public static bool Conductible(Unit u,int now)
    {
        int pulse=NextPulse(u,now);
        return pulse>0 && pulse!=u.DirectedBeat && pulse-now>=ConductLock;
    }
    public static bool StrongCue(Unit u,int now)=>Conductible(u,now) && NextPulse(u,now)-now<=ConductStart;

    public V ConductPoint(Unit u,V cursor)
    {
        if(u.Build.C==4)return u.At;
        var start=u.Action.Goal;
        var next=Ground.Path(u,start,Limit(start,cursor,ConductRange));
        return V.DistanceSquared(next,u.At)<=12*12 && Ground.Visible(u.At,next)?next:start;
    }
    Outcome Conduct(Unit u,V cursor)
    {
        int pulse=NextPulse(u,Now);
        if(u.Stunned>Now || !u.Alive)return Outcome.Locked;
        if(pulse>0 && u.DirectedBeat==pulse)return Outcome.BeatSet;
        if(!Conductible(u,Now))return Outcome.BeatLate;
        bool strong=StrongCue(u,Now);
        var prev=u.Build.C==4?u.At:u.Action.Goal;
        var site=ConductPoint(u,cursor);
        if(u.Build.C!=4)
        {
            u.Action.Goal=site;
            if(Owned(u,FieldKind.Song) is Field song)song.A=song.B=site;
        }
        u.DirectedBeat=pulse;u.StrongBeat=strong?pulse:0;
        u.Queue=null;
        Emit(Spark.Conduct,u,site,site-prev,strong?1:0,slot:Slot.R,step:(int)ActionStep.Follow);
        return Outcome.Started;
    }
    void EndSinging(Unit u)
    {
        if(Owned(u,FieldKind.Song) is Field choir)choir.End=Now;
        Emit(Spark.Cancel,u,u.At,u.Face,slot:Slot.R);
        u.Action=default;
        u.DirectedBeat=u.StrongBeat=0;
        u.QuietUntil=Now+BeatPeriod;u.BeatEnd=Now+177;
    }

    public bool CanReturn(Unit u)=>Owned(u,FieldKind.Resonance) is {} note && note.Active(Now) &&
        V.DistanceSquared(u.At,note.A)<=13*13 && Ground.Visible(u.At,note.A);

    public V ChoirStep(Unit u,V aim)
    {
        V to=aim;
        float reach=2.73f;
        if(Owned(u,FieldKind.Trail) is Field trail && trail.Active(Now))
        {
            V path=trail.B-trail.A;
            float t=V.Dot(aim-trail.A,path)/Max(.001f,path.LengthSquared());
            V foot=trail.A+path*Math.Clamp(t,0,1);
            if(V.DistanceSquared(foot,aim)<=2.24f*2.24f && V.DistanceSquared(foot,u.At)>.0225f)
            {to=foot;reach=4.34f;}
        }
        return Ground.Path(u,u.At,Limit(u.At,to,reach));
    }

    Skill SongSkill(Unit u,Slot slot,ActionStep step,Skill spec)
    {
        if(slot==Slot.E && step==ActionStep.Follow)
            return new("Rückruf","Die Glocke kehrt zu dir zurück. Sie schützt Freunde und bindet im goldenen Takt Gegner auf der Bahn.",
                Shape.Ray,13,22,0,13,BellWidth,"Seitlich aus der Verbindung gehen");
        if(slot==Slot.R)
        {
            if(step==ActionStep.Follow)return new("Dirigieren",u.Build.C==4?
                "Im goldenen Fenster den nächsten Schlag verstärken.":
                "Verlege den nächsten Schlag um bis zu 1,85 m. Im goldenen Fenster wird er stärker.",
                u.Build.C==4?Shape.Self:Shape.Disc,0,1,0,ConductRange,u.Build.C==4?3.12f:4.78f,"Der Kreis bleibt vor dem Schlag stehen");
            if(u.Build.A==4)return spec with {Name="Morgensonne",Action="Zwei starke Rettungswellen. Mit R den nächsten Schlag lenken.",Impact=63};
            if(u.Build.C==4)return spec with {Name="Wanderchor",Action="Bewege dich mit dem Chor. Mit R die Schläge verstärken.",Width=3.12f,Reach=3.12f};
            if(u.Build.B==4)return spec with {Name="Schweigegelübde",Action="Drei Schläge unterbrechen in der Mitte. Keine Heilung. Mit R den nächsten Schlag lenken."};
        }
        return spec;
    }
}
