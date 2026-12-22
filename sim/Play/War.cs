#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using V=System.Numerics.Vector2;

namespace Catallaxy.World;
public record FighterLine(int Id,string Name,Kind Kind,int Team,bool Bot,int Kills,int Deaths,int Damage,
    int Healing,int Saves,int Guarded,int Control,int Goal);
public record MatchReport(long Id,WarMode Mode,int Winner,int Ticks,int Left,int Right,string Reason,
    FighterLine[] Lines,SiegeResult? Fort=null);
public record ArenaView(long Id,WarMode Mode,int Start,int Limit,int Left,int Right,int Control,
    int[] Parties,string LeftName,string RightName,SiegeView? Fort=null);
public sealed class War
{
    public const int West=11,East=12;
    public const int Capture=30*60,PracticeLimit=300*60,BridgeWave=11*60,BridgeDelay=180;
    public static readonly V Center=new(0,360);
    public static string SideName(int team)=>team switch {West=>"Abendrot",East=>"Morgenblau",_=>"Umkämpft"};
    public readonly WarMode Mode;
    public readonly long Id;
    public int Start,Limit,Left,Right,Control;
    public readonly List<Player> Entries=[];
    readonly Dictionary<int,Rival> substitutes=[];
    public readonly Siege? Fort;
    public string TeamName(int side)=>side==West?LeftName:side==East?RightName:SideName(side);
    readonly Dictionary<int,SiegePilot> pilots=[];
    public Strategy RedPlan=Strategy.Split,BluePlan=Strategy.Split;
    readonly Dictionary<int,Marker> orders=[];
    public void Rally(Player sender,V at,int now)
    {
        if(Fort==null || !sender.InBattle)return;
        orders[sender.ActiveGroup]=new(sender.Body.Id,at,Math.Max(now,Start)+18*60,sender.Body.Name);
    }
    public Marker? Signal(int group,int now)=>orders.TryGetValue(group,out var m) && m.Until>now?m:null;
    public int Needed=>Mode switch {WarMode.Duel=>1,WarMode.Bridge=>4,_=>Fort is {Small:true}?4:16};
    public string LeftName=SideName(West),RightName=SideName(East);
    public bool Launched;
    public War(WarMode mode,long id,int start,bool practice=false,string holders="")
    {
        Mode=mode;Id=id;Start=start;
        Limit=mode switch {WarMode.Bridge=>PracticeLimit,WarMode.Duel=>5400,_=>practice?Siege.PracticeLimit:Siege.Limit};
        if(mode==WarMode.Siege)
        {
            Fort=new(practice);
            if(!practice){Fort.Defense=holders;GuildNames();}
            Right=2;
        }
    }
    void GuildNames()
    {
        if(Fort==null)return;
        RightName=Fort.Defense!=""?Fort.Defense:Fort.Attack==SideName(East)?SideName(West):SideName(East);
        LeftName=Fort.Attack!=""?Fort.Attack:RightName==SideName(West)?SideName(East):SideName(West);
    }
    public bool CanEnlist(int side,string guild)
    {
        if(Fort==null || Fort.Small || guild=="")return true;
        string same=side==West?Fort.Attack:Fort.Defense;
        string enemy=side==West?Fort.Defense:Fort.Attack;
        return guild!=enemy && (same=="" || same==guild);
    }
    public void Enlist(int side,string guild)
    {
        if(Fort==null || Fort.Small || guild=="")return;
        if(side==West)Fort.Attack=guild;else Fort.Defense=guild;
        GuildNames();
    }
    public void DropGuild(int side,string holders)
    {
        if(Fort==null || Fort.Small || Entries.Any(e=>e.Body.Side==side && e.Data.Guild!=""))return;
        if(side==West)Fort.Attack="";else Fort.Defense=holders;
        GuildNames();
    }
    public TaskPoint BridgeGoal(Unit body,int seat)
    {
        int dir=body.Side==West?1:-1;
        V point=Center+new V(dir*(seat<2?.36f:-1.18f),dir*(seat%2==0?1:-1)*1.12f);
        return new(point,1.94f,Left>1440 || Right>1440 || V.Distance(body.At,Center)>7.8f);
    }

    public Order StandIn(Battle scene,Player p,int seed)
    {
        if(!substitutes.TryGetValue(p.Body.Id,out var bot))
        {
            bot=new(unchecked(3089*seed+p.Body.Side*571+p.Seat*73),p.Seat%4<2?Approach.Press:Approach.Read);
            substitutes.Add(p.Body.Id,bot);
        }
        if(Fort is Siege keep)
        {
            if(!pilots.TryGetValue(p.Body.Id,out var pilot))
            {
                bool red=p.Body.Side==West;
                pilot=new(bot,red?RedPlan:BluePlan,(red?seed:seed/2)&1);
                pilots[p.Body.Id]=pilot;
            }
            var move=pilot.Decide(scene,p.Body,p.Seat,Id,Start,keep.View(),Signal(p.ActiveGroup,scene.Now)?.At);
            p.Request=move.Request;
            return move.Command;
        }
        var order=bot.Next(scene,p.Body,Mode==WarMode.Bridge?BridgeGoal(p.Body,p.Seat):default);
        if(bot.Passage>0)p.Request=new(Verb.Use,bot.Passage);
        return order;
    }
    public int SideCount(int side)=>Entries.Count(p=>p.Body.Side==side);
    public static V StartAt(WarMode mode,int team,int seat)
    {
        if(mode==WarMode.Siege)return Siege.Start(team,seat);
        float x=mode==WarMode.Duel?Court.Start:17.72f;
        int s=team==West?-1:1;
        float offset=mode==WarMode.Duel?0:((seat%4)-1.5f)*2.23f;
        return Center+new V(s*(x-.3f*(seat%2)),s*offset);
    }
    public V Spawn(Player p)=>StartAt(Mode,p.Body.Side,p.Seat);
    public ArenaView View()=>new(Id,Mode,Start,Limit,Left,Right,Control,
        Entries.Select(p=>p.Body.Id).ToArray(),LeftName,RightName,Fort?.View());
    public MatchReport Report(int time,int winner,string reason)
    {
        var lines=Entries.Select(p=>
        {
            var u=p.Body;var s=u.Stats;
            return new FighterLine(u.Id,u.Name,u.Kind,u.Side,p.Bot,s.Kills,s.Deaths,s.Damage,
                s.Healing,s.Saves,s.Absorbed,s.Controls,s.GoalTicks);
        }).ToArray();
        return new(Id,Mode,winner,Math.Max(0,time-Start),Left,Right,reason,lines,Fort?.Report(this));
    }
    public static string Name(WarMode mode)=>mode switch {
        WarMode.Duel=>"Duell",WarMode.Bridge=>"Brückenwacht",WarMode.Siege=>"Glocke von Grauwacht",_=>"Frieden"
    };
}

public sealed partial class Realm
{
    public War? Match {get;private set;}
    public MatchReport? Report=>Data.Report;
    public int LobbyTicks=720;
    public int MatchSeed=83;
    public int SiegeLobbyTicks=30*60;
    public Strategy AttackPlan,DefensePlan;
    readonly Queue<Player> inactive=[];
    public Func<int,int,Kind>? ChooseBot;

    void ResumeWar()
    {
        if(Data.ActiveMatch==0)return;
        long cancelled=Data.ActiveMatch;
        Data.ActiveMatch=0;
        Data.Add(cancelled,"Abgebrochen","Die unvollständige Runde wurde nach einem Neustart annulliert.");
        Change("cancelled",0,cancelled);Save();
    }

    bool Enroll(Player p,WarMode mode,int side,Loadout build,bool practice=false)
    {
        if(side is not (War.West or War.East) || p.InBattle || !p.Online || !Peace(p) ||
            !Province.Refuge(p.Body.At) || p.Casting!=null)
        {p.Say(Time,"Im Frieden an einem Wegstein anmelden");return false;}
        if(Match!=null && (Match.Mode!=mode || Match.Fort!=null && Match.Fort.Small!=practice || Match.Launched || Match.SideCount(side)>=Match.Needed))
        {p.Say(Time,"Diese Seite ist gerade belegt");return false;}
        if(Match==null)
        {
            if(mode==WarMode.Siege && !practice && side==War.West && p.Data.Guild!="" && p.Data.Guild==Data.Defenders)
            {p.Say(Time,"Deine Gilde verteidigt Grauwacht");return false;}
            int wait=mode==WarMode.Siege && !practice?SiegeLobbyTicks:LobbyTicks;
            Match=new(mode,Data.Id(),Time+wait,practice,Data.Defenders){RedPlan=AttackPlan,BluePlan=DefensePlan};
            Data.ActiveMatch=Match.Id;
            Change("formation",p.Data.Id);
            Terrain.Arena=mode;
        }
        if(!Match.CanEnlist(side,p.Data.Guild)){p.Say(Time,"Hier kämpft bereits eine andere Gilde");return false;}
        Match.Enlist(side,p.Data.Guild);
        var u=p.Body;
        var d=p.Data;
        d.Position=u.At;d.Health=u.Hp;d.Contact=u.Contact;
        u.Timers.CopyTo(d.Timers,0);
        if(build.Valid() && build.Complete && (d.Sheeted || !build.Sheet))d.Versus=d.Sheeted?Sheet.Normal(d.Kind,build):build;
        if(p.Choir!=0)StopSinging(p);
        p.Shelter=p.Wind=p.RouteHelp=0;p.Data.Blessing=0;
        p.InBattle=true;p.Seat=0;p.Reinforce=0;p.Markers.Clear();
        while(Match.Entries.Any(e=>e.Body.Side==side && e.Seat==p.Seat))p.Seat++;
        p.Preview=0;p.Trial=null;p.Casting=null;p.EscortEnd=p.RouteEnd=0;
        p.Gesture=Gesture.None;p.PartyInvite=-1;
        if(Follower(p) is Player bot){bot.Body.Hidden=true;bot.Casting=null;Sim.Purge(bot.Body);}
        Sim.Purge(u);
        u.Side=side;u.Build=d.Versus;u.Split=u.Partner=false;u.Reset(Match.Spawn(p),Time,true);
        u.Face=side==War.West?V.UnitX:-V.UnitX;
        u.Invulnerable=true;u.Input=default;
        Match.Entries.Add(p);Dirty=true;
        p.Say(Time,$"{War.Name(mode)}    ·    {Match.TeamName(side)}",110);
        return true;
    }

    Player Borrow(Kind kind,string name)
    {
        Player? next=null;
        int n=inactive.Count;
        for(int i=0;i<n;i++)
        {
            var old=inactive.Dequeue();
            if(old.Body.Kind==kind){next=old;break;}
            inactive.Enqueue(old);
        }
        if(next==null)next=Enter(Guid.NewGuid().ToString("N"),name,kind,true);
        else
        {
            next.Online=true;next.Body.Hidden=false;
            next.Body.Name=next.Data.Name=name;
            next.Body.Reset(default,Time,true);
        }
        next.Data.Experience=720;next.Data.Learned=63;next.Data.WorldSkills=7;
        return next;
    }

    static readonly string[] Company=[
        "Auri","Jaro","Sio","Matti","Yara","Rivena","Per","Ishka","Vesta","Fio","Elva","Halin","Frey","Juri","Enya","Marin",
        "Malou","Ari","Cato","Hans","Tilda","Elin","Yun","Noa","Corin","Lev","Arwenna","Kiro","Mila","Alma","Cor","Kaja"
    ];
    void CompleteTeams(War match)
    {
        foreach(int team in new[]{War.West,War.East})
        while(match.SideCount(team)<match.Needed)
        {
            int seat=0;
            while(match.Entries.Any(p=>p.Body.Side==team && p.Seat==seat))seat++;
            int k=(seat+MatchSeed+team)%Catalog.Available;
            var kind=ChooseBot?.Invoke(team,seat)??(Kind)k;
            var name=Company[seat+(team==War.West?0:16)]+" Bot";
            var p=Borrow(kind,name);
            var build=Loadout.Template((seat+MatchSeed)%3);
            if(!Enroll(p,match.Mode,team,build,match.Fort?.Small??false))throw new InvalidOperationException("Bot could not enter");
        }
        match.Launched=true;Sim.ContestStart=match.Start;
        foreach(var p in match.Entries)
        {
            p.Body.Invulnerable=false;
            p.Body.Safe=Time+(match.Fort==null?76:Siege.Grace);
            if(match.Fort!=null)
            {
                p.Say(Time,p.Body.Side==War.West?"Rammbock eskortieren oder beide Winden bedienen":"Haltet den Rammbock auf und sichert die Winden",186);
                continue;
            }
            p.Say(Time,match.Mode==WarMode.Bridge?"Haltet die Mitte insgesamt 30 Sekunden":"Auf in den Kampf",169);
        }
    }

    void BeforeWar()
    {
        if(Match is not War match)return;
        if(!match.Launched)
        {
            if(Time+1>=match.Start)CompleteTeams(match);
            else foreach(var p in match.Entries)p.Body.Input=default;
        }
        if(!match.Launched)return;
        foreach(var p in match.Entries)
        {
            var u=p.Body;
            if(!p.Online)continue;
            if(p.Bot)u.Input=match.StandIn(Sim,p,MatchSeed);
            if(!u.Alive)continue;
            if(u.Input.HasAction || p.Request.Verb==Verb.Use)match.Fort?.Interrupt(p,Time+1);
            if(u.Input.Cast!=Slot.None || u.Input.Attack)u.Safe=0;
        }
    }

    void AdvanceWar()
    {
        if(Match is not War match || !match.Launched)return;
        int elapsed=Time-match.Start;
        if(match.Fort!=null)
        {
            int side=match.Fort.Advance(this,match);
            if(side!=0)Finish(side,side==War.West?"Glocke geläutet":"Zeit abgelaufen");
            return;
        }
        if(match.Mode==WarMode.Duel)
        {
            var a=match.Entries[0].Body;var b=match.Entries[1].Body;
            foreach(var p in match.Entries)
            {
                if(p.Online || Time-p.LastPacket>600)continue;
                return;
            }
            if(!a.Alive || !b.Alive || elapsed>=match.Limit)
            {
                float v=a.Alive?a.Hp/(float)a.MaxHp:0,w=b.Alive?b.Hp/(float)b.MaxHp:0;
                Finish(v==w?0:v>w?a.Side:b.Side,elapsed>=match.Limit?"Restleben":"Entschieden");
            }
            return;
        }
        int west=0,east=0;
        foreach(var p in match.Entries)
        {
            if(!p.Online)continue;
            var u=p.Body;
            if(u.Hp<=0)
            {
                if(elapsed%War.BridgeWave==0 && Time-u.LostAt>=War.BridgeDelay)
                {
                    u.Reset(match.Spawn(p),Time,false);u.Safe=Time+171;
                    Sim.Emit(Spark.Rise,u,u.At);
                }
                continue;
            }
            if(V.DistanceSquared(u.At,War.Center)<=4.13f*4.13f)
            {
                u.Stats.GoalTicks++;
                if(u.Side==War.West)west++;
                if(u.Side==War.East)east++;
            }
        }
        match.Control=west>0 && east==0?War.West:east>0 && west==0?War.East:0;
        if(match.Control==War.West)match.Left++;
        if(match.Control==War.East)match.Right++;
        if(match.Left>=War.Capture || match.Right>=War.Capture)
            Finish(match.Left>match.Right?War.West:War.East,"30 Sekunden Kontrolle");
        else if(elapsed>=match.Limit && match.Left!=match.Right)
            Finish(match.Left>match.Right?War.West:War.East,elapsed==match.Limit?"Zeit abgelaufen":"Erster freier Punkt");
    }

    void Restore(Player p)
    {
        var u=p.Body;
        p.InBattle=false;p.Reinforce=0;p.Markers.Clear();Sim.Purge(u);
        u.Side=1;u.Invulnerable=u.Partner=false;
        var d=p.Data;
        u.Build=d.Build;u.Reset(d.Position,Time,true);
        u.Hp=d.Health;u.Contact=d.Contact;
        d.Timers.CopyTo(u.Timers,0);
        u.Hidden=!p.Online;
        if(p.Bot)
        {
            u.Hidden=true;p.Online=false;
            inactive.Enqueue(p);
        }
    }
    void Finish(int winner,string reason)
    {
        var match=Match!;
        var report=match.Report(Time,winner,reason);
        Data.Report=report;
        if(match.Fort is {Small:false} && winner!=0)
        {
            Data.Banner=match.TeamName(winner);
            Data.BellTick=Time;
            // Mercenaries can fly a neutral banner. Only an enlisted guild
            // can reserve the seat on the following day.
            Data.Defenders=winner==War.West?match.Fort.Attack:match.Fort.Defense;
            Data.LastSiege=report;
        }
        var text=winner==0?"Ohne Sieger":match.TeamName(winner)+" gewinnt";
        Data.Add(match.Id,War.Name(match.Mode)+(match.Fort?.Small==true?" · Übung":""),text+"   ·   "+reason);
        Data.ActiveMatch=0;
        Change(winner==0?"cancelled":"result",0,match.Id);
        foreach(var p in match.Entries)
        {
            Restore(p);p.Say(Time,text+"   ·   "+reason,230);
        }
        Match=null;Terrain.Arena=WarMode.Peace;Terrain.Doors=Access.None;
    }
}

public static partial class Tactics
{
    public static Order Objective(Battle sim,Unit u,WarMode mode,int seat,int seed)
    {
        if(!u.Alive)return default;
        var target=sim.Nearest(u,u.At,mode==WarMode.Duel?42:15);
        var goal=War.Center;
        if(mode==WarMode.Duel)
            {
            if(target!=null)return Fight(sim,u,target,seat+seed);
            goal+=Court.Patrol(sim.Now);
            return new(Court.Toward(u.At-War.Center,goal-War.Center)+War.Center-u.At,goal);
        }
        float angle=(seat+seed%9)*1.57f+(u.Side==War.West?0:MathF.PI);
        V spot=goal+Battle.Rotate(V.UnitY,angle)*(1+seat%3*.84f);
        float range=V.Distance(u.At,goal);
        if(target!=null && (range<4.2f || V.Distance(u.At,target.At)<2.78f ||
            range<7 && u.Kit!.Reach>4 && seat%2!=0))
        {
            var action=Fight(sim,u,target,seat+seed);
            if(action.HasAction && (range<=4 || action.Cast!=Slot.None || seat%2!=0))return action;
        }
        if(V.Distance(u.At,spot)>.39f)return new(spot-u.At,spot);
        return default;
    }
}
