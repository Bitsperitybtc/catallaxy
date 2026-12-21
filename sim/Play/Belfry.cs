#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.World;
public sealed partial class Realm
{
    public Foundry? Dungeon {get;private set;}
    Unit? founder;
    Unit[]? newts;
    bool InFurnace(Player p)=>Dungeon!=null && Dungeon.Party.Contains(p);
    bool ReadyForLift(Player p,int seats)
    {
        if(p.Bot || !Peace(p) || p.Casting!=null || !Province.Stop(Site.Lift).Close(p.Body.At))return false;
        if(Dungeon==null)return true;
        var f=Dungeon;
        return f.Phase is BellPhase.Entry or BellPhase.Ready && p.Group>=0 && f.Party.Count+seats<=4 &&
            f.Party.Any(q=>q.Online && q.Group==p.Group);
    }
    void Lift(Player p,Request r,long prior)
    {
        var helper=Follower(p);
        if(helper is not {Online:true})helper=null;
        if(!ReadyForLift(p,helper==null?1:2))
        {p.Say(Time,"Der Korb wartet auf die nächste Expedition   ·   Bis zu vier in einer Gruppe");return;}
        if(r.Verb==Verb.Visit){p.Preview=r.Id;p.PreviewUntil=Time+660;return;}
        if(r.Verb!=Verb.Accept || prior!=r.Id || p.PreviewUntil<=Time)
        {p.Say(Time,"Reiseziel erneut prüfen");return;}
        if(Dungeon==null)
        {
            founder??=Sim.Spawn(Kind.Founder,20,Foundry.Anvil);
            var boss=Species.Get(Kind.Founder);
            founder.MaxHp=boss.Life;founder.Speed=0;founder.Radius=boss.Radius;
            newts??=Foundry.Nests.Select(x=>PlaceBeast(Kind.Newt,x)).ToArray();
            Dungeon=new(Data.Id(),founder,newts);
            ResetFurnace(Dungeon);
        }
        void SendBelow(Player q)
        {
            var f=Dungeon!;
            q.Body.At=q.Body.Prev=Foundry.Cage+new V(0,(f.Party.Count-1.5f)*1.17f);
            q.Body.Input=default;q.Body.Queue=null;q.Body.LinkEnd=0;
            q.Casting=null;q.Gesture=Gesture.None;q.Preview=q.Wind=q.RouteHelp=0;q.EscortEnd=q.RouteEnd=0;
            if(q.Choir!=0)StopSinging(q);
            q.Trail.Clear();
            f.Party.Add(q);
            q.Say(Time,"Versunkene Gießerei   ·   Durch die Schlotgalerie nach Osten",220);
            Sim.Emit(Spark.Rise,q.Body,q.Body.At);
        }
        SendBelow(p);
        if(helper!=null)SendBelow(helper);
        Change("lift",p.Data.Id);
    }

    void ResetFurnace(Foundry f)
    {
        var boss=f.Founder;
        Sim.Purge(boss);boss.Reset(Foundry.Anvil,Time,true);
        boss.Invulnerable=true;boss.Face=-V.UnitX;
        for(int i=0;i<f.Lizards.Length;i++)
        {
            var u=f.Lizards[i];
            Sim.Purge(u);helpers[u.Id].Clear();
            u.Reset(Foundry.Nests[i],Time,true);
            u.Face=new V(-.79f,.61f);
        }
        f.Cancel();f.Phase=BellPhase.Entry;f.Clean=true;f.People=0;
        f.End=f.Count=f.Began=f.Waves=f.LockedUntil=f.Required=f.ValveIndex=0;
    }
    void Withdraw(Player p)
    {
        var f=Dungeon;
        if(f==null || !f.Party.Remove(p))return;
        if(f.TurnedBy==p.Body.Id)f.Cancel();
        var u=p.Body;
        Sim.Purge(u);
        u.At=u.Prev=Province.Sluice;
        u.Input=default;u.Action=default;u.Queue=null;u.Target=-1;u.LinkEnd=0;
        u.Safe=Time+75;u.Stunned=u.Rooted=u.Slow=0;
        u.Contact=Time-301;
        if(u.Hp<=0)u.Hp=1;
        p.Casting=null;p.Gesture=Gesture.None;p.Trail.Clear();
        if(Follower(p) is {} mate && f.Party.Contains(mate))Withdraw(mate);
        p.Say(Time,"Am Förderkorb   ·   Flüsterforst");
        if(!p.Bot)Change("up",p.Data.Id);
        if(f.Party.Count!=0 || Dungeon==null)return;
        foreach(var v in f.Lizards){Sim.Purge(v);v.Hidden=true;}
        Sim.Purge(f.Founder);f.Founder.Hidden=true;Dungeon=null;
    }

    void HandleFurnace(Player p,Request r)
    {
        if(Dungeon is not Foundry f || !f.Party.Contains(p) || p.Bot || p.InBattle ||
           r.Id!=f.Id || r.Index<0 || r.Index>(int)Handle.Listen)return;
        var task=(Handle)r.Index;
        var u=p.Body;
        if(task==Handle.Exit)
        {
            if(f.Active){p.Say(Time,"In der laufenden Prüfung mit der Gruppe zurückziehen");return;}
            if(Foundry.Approach(u.At) || f.Phase is BellPhase.Won or BellPhase.Wipe)Withdraw(p);
            else p.Say(Time,"Der Förderkorb wartet im Westen");
            return;
        }
        if(task==Handle.Encore)
        {
            if(f.Phase==BellPhase.Won)
            {
                if(f.Party.Any(q=>q.Online && !q.Bot && q!=p && !Foundry.AtGate(q.Body.At)))
                {p.Say(Time,"Für einen neuen Versuch an der Schwelle sammeln");return;}
                ResetFurnace(f);
                foreach(var q in f.Party)q.Body.Reset(Foundry.Cage,Time,false);
                return;
            }
            if(f.Phase!=BellPhase.Wipe || Time<f.Until)return;
            f.Phase=BellPhase.Ready;
            foreach(var q in f.Party)
            {
                if(!q.Online)continue;
                q.Body.Reset(Foundry.Threshold,Time,false);q.Say(Time,"Ein neuer Versuch   ·   V am Amboss");
            }
            return;
        }
        if(!u.Alive || !u.Free(Time) || p.Casting!=null)return;
        if(task==Handle.Listen && V.DistanceSquared(Foundry.Hidden,u.At)<10 && Peace(p))
        {
            if(p.Data.Memories.Add("Hammerlied"))Change("bell-song",p.Data.Id);
            var echo=Activity.FirstOrDefault(b=>b.Where==Site.Song);
            if(echo!=null && echo.By!=p.Data.Name && echo.With=="")
            {
                Activity[Activity.IndexOf(echo)]=echo with {With=p.Data.Name,End=Time+810};
                long eventId=Data.Id();
                Data.Add(eventId,"Die erste Glocke",echo.By+" und "+u.Name+" haben das alte Hammerlied zum Klingen gebracht.");
                Change("hammer",p.Data.Id,eventId);
            }
            else if(echo==null)Activity.Add(new(Site.Song,Time,Time+940,u.Name));
            Sim.Emit(Spark.Service,u,Foundry.Hidden);p.Say(Time,"Ein altes Hammerlied   ·   Drei hohe Töne und ein tiefer");return;
        }
        if(task==Handle.Begin && f.Phase==BellPhase.Ready && Foundry.AtGate(u.At))
        {
            if(f.Party.Any(q=>!q.Online || !q.Body.Alive || V.DistanceSquared(q.Body.At,Foundry.Threshold)>72))
            {p.Say(Time,"Mit deiner Gruppe an der Schwelle sammeln");return;}
            BeginCasting(f);return;
        }
        int index=task==Handle.Copper?0:task==Handle.Jade?1:-1;
        if(!Foundry.NeedsValve(f.Phase) || index<0 || !Foundry.Turnable(index,u.At))return;
        if(index!=f.ValveIndex)
        {p.Say(Time,f.ValveIndex==0?"Das Kupferrad im Norden leuchtet":"Das Jaderad im Süden leuchtet");return;}
        if(f.TurnedBy>=0 || f.LockedUntil>Time)return;
        f.TurnedBy=u.Id;f.Started=Time;f.Complete=Time+Foundry.TurnTicks(f.People);
        p.Say(Time,"Rad drehen   ·   Kurz stillstehen",Foundry.TurnTicks(f.People));
    }

    void BeginCasting(Foundry f)
    {
        f.Attempt++;
        f.Phase=BellPhase.Waves;f.Began=Time;f.People=f.Party.Count;
        f.End=Time+Foundry.TimeLimit(f.People);
        f.NextWave=Time+36;f.Waves=f.Count=f.Required=f.ValveIndex=f.LockedUntil=0;f.Cancel();
        var u=f.Founder;
        u.MaxHp=Species.Get(u.Kind).Life+963*(f.People-1);
        u.Reset(Foundry.Anvil,Time,true);
        u.Face=-V.UnitX;u.Contact=Time;u.Invulnerable=true;
        foreach(var p in f.Party)
        {
            p.Body.Contact=Time;p.Body.Split=false;
            Sim.Purge(p.Body);
            p.Say(Time,"Der erste Schlag   ·   Bleib in der offenen Kerbe",136);
        }
    }

    void BeginValves(Foundry f,bool last)
    {
        f.Phase=last?BellPhase.Storm:BellPhase.Cool;
        f.Cancel();f.ValveIndex=last?1:0;f.Count=0;
        f.Required=Foundry.Turns(f.People);
        f.Founder.Invulnerable=true;
        f.NextWave=Time+39;f.LockedUntil=Time;
        foreach(var q in f.Party)q.Say(Time,last?"Die Ringe kehren zurück   ·   Mit Jade beginnen":"Jetzt kühlen   ·   Zuerst Kupfer, dann Jade",155);
    }
    void CheckTurn(Foundry f)
    {
        if(f.TurnedBy<0)return;
        var actor=Sim.At(f.TurnedBy);
        if(actor==null || !actor.Free(Time) || !Foundry.Turnable(f.ValveIndex,actor.At) ||
            actor.At!=actor.Prev || actor.LastHit>f.Started || actor.Rooted>Time)
        {f.Cancel();return;}
        if(f.Complete>Time)return;
        Sim.Emit(Spark.Service,actor,Foundry.Valve(f.ValveIndex));
        f.Cancel();f.Count++;f.LockedUntil=Time+21;f.ValveIndex=1-f.ValveIndex;
        if(f.Count!=f.Required)return;
        f.Phase=f.Phase==BellPhase.Cool?BellPhase.Strike:BellPhase.Last;
        f.Founder.PhaseFloor=f.Phase==BellPhase.Strike?(int)(f.Founder.MaxHp*.54f):0;
        f.Founder.Invulnerable=false;f.NextHammer=Time+34;
        foreach(var q in f.Party)q.Say(Time,"Die Glocke klingt   ·   Greif den Kern an",127);
    }

    void FailedPour(Foundry f,string reason)
    {
        f.Cancel();f.Phase=BellPhase.Wipe;f.Until=Time+120;f.Clean=false;
        Sim.Purge(f.Founder);
        f.Founder.Invulnerable=true;f.Founder.Action=default;f.Founder.Target=-1;
        foreach(var p in f.Party)p.Say(Time,reason+"   ·   Neuer Versuch über V",310);
    }

    void FinishPour(Foundry f)
    {
        f.Cancel();f.Phase=BellPhase.Won;
        string elapsed=Distinctions.Duration(Time-f.Began);
        var names=new List<string>();
        foreach(var p in f.Party)
        {
            if(!p.Online || p.Bot)continue;
            var page=Page(p,Kind.Founder);page.Seen=1;page.Kills++;page.Weathers|=1;
            names.Add(p.Body.Name);
            Advance(p,Species.Get(Kind.Founder).XP);
            p.Say(Time,"Die Glocke ist gegossen   ·   "+elapsed+"   ·   V für den Rückweg",352);
            if(f.Clean && f.People==1 && Solo(p))FinishFeat(p,Feat.Bronze,f.Began);
        }
        long eventId=Data.Id();
        Data.Add(eventId,"Versunkene Gießerei",string.Join(", ",names)+"   ·   "+elapsed+"   ·   "+f.Count+" Ventile im Finale");
        Change("foundry",0,eventId);
    }
    void AdvanceFurnace()
    {
        if(Dungeon is not Foundry f)return;
        // Keep a disconnected slot for thirty seconds. A missing party
        // member must never prevent the rest from starting forever.
        for(int i=f.Party.Count-1;i>=0;i--)
        {
            if(i>=f.Party.Count)continue;
            var missing=f.Party[i];
            if(missing.Online || missing.Bot || Time-missing.LastPacket<=1800)continue;
            Withdraw(missing);
        }
        if(Dungeon==null)return;
        if(!f.Party.Any(p=>p.Online && !p.Bot))
        {
            if(f.Vacant==0)f.Vacant=Time;
            if(Time-f.Vacant>1800)
                foreach(var p in f.Party.ToArray())Withdraw(p);
            return;
        }
        f.Vacant=0;
        var boss=f.Founder;
        if(f.Phase==BellPhase.Entry && f.Lizards.All(x=>!x.Alive))
        {
            f.Phase=BellPhase.Ready;
            foreach(var p in f.Party)p.Say(Time,"Schlotgalerie frei   ·   Am Amboss die Glocke prüfen",192);
        }
        if(!f.Active)return;
        if(!boss.Alive){FinishPour(f);return;}
        boss.Contact=Time;
        Unit? closest=null;
        float range=10000;
        foreach(var p in f.Party)
        {
            var a=p.Body;
            if(!a.Alive || !p.Online)continue;
            a.Contact=Time;
            if(p.Bot)continue;
            float d=V.DistanceSquared(Foundry.Anvil,a.At);
            if(d<range){range=d;closest=a;}
        }
        if(closest==null || Time>=f.End || range>20*20)
        {
            FailedPour(f,closest==null?"Gefallen":Time>=f.End?"Die Form ist überhitzt":"Die Glocke verstummt");
            return;
        }
        if(f.Phase==BellPhase.Waves && f.Waves>=2+(f.People>2?1:0) && Time>=f.NextWave)
            BeginValves(f,false);
        if(f.Phase==BellPhase.Strike && boss.Hp<=boss.MaxHp*.54f)
            BeginValves(f,true);
        CheckTurn(f);
        if(!boss.Action.Ready)return;
        if((f.Phase is BellPhase.Waves or BellPhase.Storm or BellPhase.Last) && Time>=f.NextWave)
        {
            V dir=f.Phase==BellPhase.Waves?
                RotateSlot(f.Waves):Battle.Normal(Foundry.Valve(f.ValveIndex)-boss.At,-V.UnitX);
            Sim.BellWave(boss,dir);
            f.Waves++;
            f.NextWave=Time+Foundry.WaveInterval(f.People);
            return;
        }
        if(f.Phase is BellPhase.Strike or BellPhase.Last && Time>=f.NextHammer)
        {
            Sim.Hammer(boss,closest);
            f.NextHammer=Time+111;
        }
    }

    static V RotateSlot(int wave)=>Battle.Rotate(-V.UnitX,wave switch {0=>.42f,1=>-.73f,_=>.31f});

    void FurnaceBurn(Unit u)
    {
        if(Dungeon is Foundry f && f.Party.Any(p=>p.Body==u))f.Clean=false;
    }

    void FurnaceRespawn(Player p)
    {
        if(Dungeon is not Foundry f || p.Body.Alive)return;
        if(f.Phase==BellPhase.Wipe)
        {
            HandleFurnace(p,new(Verb.Operate,f.Id,(int)Handle.Encore));return;
        }
        if(f.Active){p.Say(Time,"Die Gruppe kämpft noch   ·   Nach der Runde mit V aufstehen");return;}
        p.Body.Reset(f.Phase==BellPhase.Entry?Foundry.Cage:Foundry.Threshold,Time,false);
        p.Say(Time,"Wieder auf den Beinen");
    }
}
