using System;
using static System.MathF;
using Godot;
using Catallaxy.World;
using V=System.Numerics.Vector2;
namespace Catallaxy.Play;

internal partial class Playfield
{
    int dangerUntil,shaft,turning,ringStart;
    long heardMatch,heardVerdict;
    SiegeView? seenFort;
    bool heardTown;

    void SiegeSound()
    {
        if(View==null)return;
        void Hit(Cue cue,float gain)
        {
            if(!Muted && Config.Sound>0 && gain>.001f)
                audio.Play(cue,gain*Config.Sound);
        }
        float Near(V p)=>1-Mathf.SmoothStep(4,21,V.Distance(Hero.At,p));
        if(View.People.Report is {Fort:{}} report && heardVerdict!=report.Id)
        {
            if(heardTown && (heardMatch==report.Id || !report.Fort.Small && Province.Zone(Hero.At)==Region.Town))
                Hit(report.Winner==War.West?Cue.Coda:Cue.Hold,1.42f);
            heardVerdict=report.Id;
        }
        heardTown=true;
        if(!InMatch || View.People.Arena is not {Fort:{} keep} war)
        {
            seenFort=null;dangerUntil=0;return;
        }
        if(heardMatch!=war.Id)
        {
            heardMatch=war.Id;seenFort=keep;ringStart=shaft=turning=0;dangerUntil=0;
        }
        var prior=seenFort??keep;
        int step=keep.Ram/(Siege.Run/54);
        if(step>shaft)
        {
            shaft=step;
            if(keep.Ram>prior.Ram)Hit(Cue.Timber,.53f*Near(Siege.Cart(keep.Ram)));
        }
        if(keep.Open!=prior.Open)
        {
            float y=keep.RamAt==prior.RamAt?Citadel.Stream*Sign(Hero.At.Y-360):0;
            float close=Near(War.Center+new V(Citadel.Gate,y));
            Hit(Cue.Breach,.42f+1.01f*close);
            if(!Config.NoShake && !Config.Reduced)Shake=.29f*close;
            dangerUntil=Time+57;
        }
        if(keep.North.Owner!=prior.North.Owner || keep.South.Owner!=prior.South.Owner)
            Hit(Cue.Beacon,.93f);
        for(int i=0;i<2;i++)
        {
            if(keep.Work(i) is not Hoist grip || Time<turning)continue;
            float close=Near(grip.At);
            if(close>0){turning=Time+35;Hit(Cue.Pulley,.82f*close);}
        }
        if(keep.Bell is Hoist rope && ringStart!=rope.Start)
        {
            ringStart=rope.Start;Hit(Cue.Summons,.98f);
            dangerUntil=Time+85;
        }
        foreach(var u in Sim.Actors)
            if(u.Alive && u.Kind==Kind.Iven && u.Action.Slot==Slot.R && u.Action.Impact>Time &&
                V.DistanceSquared(Hero.At,u.At)<324 && Sim.Sight(Hero,u))
                dangerUntil=Math.Max(dangerUntil,u.Action.Impact+11);
        seenFort=keep;
    }
}
