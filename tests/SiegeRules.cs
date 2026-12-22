#nullable enable
using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using Catallaxy.World;
using V=System.Numerics.Vector2;

internal static partial class Checks
{
    internal static void SiegeTests()
    {
        int initial=checks;
        CheckFortress(true);CheckFortress(false);CheckBanner();AnonymousBanner();
        // Seed 85, Wheels vs Split, frame 1784. The path tolerance once
        // admitted a shadow point just inside the southern watchtower.
        var land=new Province{Arena=WarMode.Siege,Doors=Access.Locks};
        var sim=new Battle(land);
        var nyra=sim.Spawn(Kind.Nyra,War.West,new V(8.546636f,374.31198f));
        var inside=new V(5.5922976f,375.7965f);
        Test(land.CanStand(nyra.At) && !land.CanStand(inside),"edge of southern watchtower");
        nyra.Input=new(default,inside,Slot.W);
        sim.Advance();
        for(int i=0;i<12;i++)sim.Advance();
        Test(sim.Owned(nyra,FieldKind.Shadow) is {} near && land.CanStand(near.A),"no anchor inside stone");
        nyra.Timers[(int)Slot.W]=0;nyra.AltEnd=0;
        nyra.Input=new(default,nyra.At+V.UnitX,Slot.W);
        for(int i=0;i<20;i++)sim.Advance();
        Test(sim.Owned(nyra,FieldKind.Shadow)!=null,"clear ground still valid");
        Console.WriteLine($"OK  {checks-initial} siege checks");
    }
    const string Dawn="Distelfalken",Dusk="Wolkenschilde";
    public static void CheckFortress(bool small,string file=":memory:",string cut="")
    {
        using var store=new Archive(file);
        var realm=new Realm(store){LobbyTicks=15,SiegeLobbyTicks=15};
        int count=small?4:16;
        var crew=new Player[count*2];
        var passes=new string[count*2];
        void Step(int n=1){for(int i=0;i<n;i++)realm.Step();}
        void Order(Player p,Request req=default,V move=default,Slot cast=Slot.None)=>
            realm.Submit(p,new(new(move,p.Body.At+V.UnitX*2,cast,Number:p.Ack+1),req));
        for(int i=0;i<crew.Length;i++)
        {
            passes[i]=Identity();
            crew[i]=realm.Enter(passes[i],"Licht "+i,(Kind)(i%8));
            Order(crew[i],new(i%count==0?Verb.CreateGuild:Verb.JoinGuild,Text:i<count?Dawn:Dusk));
        }
        Step();
        Test(crew.Select((p,i)=>p.Data.Guild==(i<count?Dawn:Dusk)).All(ok=>ok),"two named guilds");
        var a=crew[0];var b=crew[1];var d=crew[count];var e=crew[count+1];
        a.Body.Hp=357;
        var before=a.Body.At;
        Verb join=small?Verb.SiegePractice:Verb.JoinSiege;
        for(int i=0;i<crew.Length;i++)
            Order(crew[i],new(join,Index:i<count?War.West:War.East,Build:Loadout.Template(i%3)));
        Step();
        var war=realm.Match!;var fort=war.Fort!;
        Test(war.Id==realm.Data.ActiveMatch && war.Mode==WarMode.Siege && fort.Small==small && war.Needed==count &&
             war.Entries.Count==2*count && !war.Launched && war.Limit==(small?8:20)*3600,"seats and deadline");
        Test(war.Entries.TrueForAll(p=>!p.Bot && p.Body.Invulnerable && realm.Terrain.CanStand(p.Body.At)),"exact assembly");
        Test(war.Entries.Select(p=>p.Body.At).Distinct().Count()==2*count,"all start places unique");
        Test(war.Entries.GroupBy(p=>p.ActiveGroup).All(group=>group.Count()==4),"squads of four");
        if(!small)Test(war.LeftName==Dawn && war.RightName==Dusk,"names locked");
        // Break a hole in a full waiting list, then rejoin. No duplicate
        // seat can silently replace the last player of the squad.
        Order(b,new(Verb.ExitMatch));Step();
        Test(!b.InBattle && war.Entries.Count==count*2-1,"withdraw");
        Order(b,new(join,Index:War.West));Step();
        Test(b.InBattle && b.Seat==1 && crew[2].Seat==2,"return to a free seat");
        Order(a,new(Verb.Chat,Index:(int)Audience.Party,Text:"Zum Turm"));Step();
        Test(crew.Count(p=>p.Posts.Any(q=>q.Body=="Zum Turm"))==4 && b.Posts.Count==1 && d.Posts.Count==0,"only the squad");
        Step(war.Start-realm.Time);
        Test(war.Launched && war.Entries.All(p=>p.Body.Safe>realm.Time),"launch");
        Step(Siege.Grace);
        Snapshot WireState(Player p)=>Wire.Read([..Wire.Public(realm,[]),..Wire.Private(p)]);
        var state=WireState(a);
        Test(state.People.Arena?.Fort==fort.View() && ((Province)state.Sim.Ground).Doors==Access.None &&
             state.People.Players.Single(x=>x.Id==a.Body.Id).Group==a.ActiveGroup,"wire state");
        foreach(var p in crew)
        {
            var u=p.Body;
            u.At=Siege.Base(u.Side,p.Seat);
            Test(realm.Terrain.CanStand(u.At),"protected fallback");
        }
        void Work(Player p,int key)=>Order(p,new(Verb.SiegeUse,war.Id,key));
        void Turn(Player p,int key)
        {
            p.Body.At=Siege.Target(key);
            Work(p,key);Step();
            Test(fort.Working(key)?.Id==p.Body.Id,"began "+key);
        }
        void Home(Player p)=>p.Body.At=Siege.Base(p.Body.Side,p.Seat);
        V gate=War.Center+new V(Citadel.Gate,0);
        V tide=gate+V.UnitY*Citadel.Stream;
        bool Open(V at)=>realm.Terrain.CanStand(at) && realm.Terrain.Visible(at-V.UnitX*2,at+V.UnitX*2);
        Test(!Open(gate) && !Open(tide),"physical doors");
        a.Body.At=Siege.Target(2);
        Work(a,2);Step();
        Test(fort.Working(2)==null,"no bell before route");
        Home(a);
        Turn(a,0);Step(fort.TurnTime-1);
        Test(fort.Turned==0 && fort.Working(0)!=null,"winch incomplete on penultimate frame");
        a.Body.Rooted=realm.Time+9;Step(14);
        Test(fort.Turned==0 && fort.Working(0)==null,"root on last tick");
        Turn(a,0);
        Step(fort.TurnTime);Home(a);
        Test(fort.Turned==1 && fort.Open==Access.None,"one winch");
        Turn(d,0);
        Step(fort.TurnTime);Home(d);
        Test(fort.Turned==0,"reverse");
        Turn(a,0);Step(fort.TurnTime);Home(a);
        a.Body.At=Siege.Target(1);d.Body.At=Siege.Target(0);
        Work(a,1);Work(d,0);Step(fort.TurnTime+1);
        Test(fort.Turned==2 && fort.Open==Access.None,"simultaneous reversal");
        Home(a);Home(d);
        if(small)
        {
            Turn(b,0);Step(fort.TurnTime);Home(b);
            Test(fort.Open==Access.Locks && !Open(gate) && Open(tide) && Open(gate-V.UnitY*Citadel.Stream),"two side gates");
            d.Body.At=Siege.Target(1);Work(d,1);Step(fort.TurnTime+1);Home(d);
            Test(fort.Turned==3 && fort.Working(1)==null,"permanent access");
        }
        else
        {
            a.Body.At=Siege.Cart(0);d.Body.At=a.Body.At+V.UnitY*2;
            Step(120);
            Test(fort.Ram==0,"contested escort stops");Home(d);
            for(int i=0;i<Siege.Run/2;i++){a.Body.At=Siege.Cart(fort.Ram);Step();}
            Test(fort.Open==Access.Gate && Open(gate) && !Open(tide),"main gate");
            Home(a);
        }
        var copy=WireState(a);
        Test(((Province)copy.Sim.Ground).Doors==fort.Open && copy.People.Arena!.Fort==fort.View(),"door state reaches clients");
        a.Body.At=Siege.Target(2);Work(a,2);Step();
        Test(fort.Working(2)==null,"even after breach need a flag");Home(a);
        a.Body.At=Siege.Tower(0);d.Body.At=a.Body.At+V.UnitY*1.3f;
        Step(203);Test(fort.View().North.Change==0,"equal teams");
        Home(d);Step(Siege.Claim/2-1);
        Test(!fort.Held(War.West),"not yet held");Step();
        Test(fort.Own(0,War.West) && war.Left==1 && war.Right==1,"captured");
        Home(a);
        foreach(var p in crew)
        for(int k=0;k<4;k++)
        {
            var at=fort.Return(p.Body.Side,p.Seat,k);
            Test(realm.Terrain.CanStand(at) && !Siege.Close(at,Siege.Tower(0),Siege.Radius) &&
                !Siege.Close(at,Siege.Tower(1),Siege.Radius),"wave spawn outside point");
        }
        Turn(a,2);Step(9);Order(a,move:V.UnitX);Step();
        Test(fort.Working(2)==null,"movement interruption");
        Turn(a,2);Step(21);a.Body.Stunned=realm.Time+25;Step();
        Test(fort.Working(2)==null,"stun interruption");Step(26);
        Turn(a,2);Step(10);realm.Leave(a);Step();
        Test(fort.Working(2)==null,"connection lost at rope");
        Test(realm.Enter(passes[0],"Ignoriert",Kind.Sera)==a && a.InBattle && a.Seat==0,"same seat");
        Turn(a,2);d.Body.At=Siege.Tower(0);
        Step(Siege.Claim/2);
        Test(!fort.Held(War.West) && fort.Working(2)==null,"loss of last tower interrupts");
        Home(d);b.Body.At=Siege.Tower(0);Step(Siege.Claim/2);Home(b);
        Turn(a,2);
        Step(Siege.Ring-1);
        Test(realm.Report==null && fort.Working(2)?.End==realm.Time+1,"not before eight seconds");
        if(cut=="before")realm.BeforeCommit=()=>PauseAt("before",war.Id,realm.Time);
        Step();
        if(cut=="after")PauseAt("after",war.Id,realm.Time);
        var report=realm.Report!;
        Test(realm.Match==null && realm.Data.ActiveMatch==0 && report.Winner==War.West &&
            report.Fort is {PeakBell:Siege.Ring,Retakes:1,Captures:3,Attempts:5,Broken:4} r &&
            r.Small==small && report.Lines.Length==count*2 && report.Lines.First(x=>x.Id==a.Body.Id).Goal>=Siege.Ring,
            "eight second bell "+report.Fort);
        Test(a.Body.At==before && a.Body.Hp==357 && !a.InBattle && realm.Terrain.Doors==Access.None &&
             realm.Data.Stories.Count(x=>x.Event==report.Id)==1,"restored at home, one result");
        var data=store.Read();
        Test(data.Banner==(small?"":Dawn) && data.Defenders==data.Banner && (data.LastSiege!=null)==!small,"banner survives only main match");
        Console.WriteLine($"BELL_OK {count}v{count} tick={report.Ticks} {report.Fort}");
    }
}
