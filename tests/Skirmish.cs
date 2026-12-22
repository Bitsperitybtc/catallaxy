using System;
using System.Collections.Generic;
using System.Linq;
using Catallaxy.World;
using V=System.Numerics.Vector2;

internal static partial class Checks
{
    static MatchReport ExerciseBridge(bool aid,List<int> traces,WarMode mode=WarMode.Bridge,bool actors=true,int seed=83)
    {
        using var store=new Archive(":memory:");
        var realm=new Realm(store){LobbyTicks=21,MatchSeed=seed};
        var key=Identity();
        var a=realm.Enter(key,"Ines",Kind.Iven);
        string bTicket=Identity();var b=realm.Enter(bTicket,"Hajo",Kind.Kael);
        if(aid)
        {
            a.Data.Sharpened=36000;b.Escort=a.Body.Id;b.EscortEnd=1200;
            a.Data.BrewUntil=b.Data.BrewUntil=36000;b.Data.Surefoot=true;
            b.Data.VeilUntil=36000;b.Data.Blessing=36000;
        }
        a.Body.Hp=477;
        a.Body.Timers[1]=117;
        a.Data.Services[1]=9500;
        var origin=a.Body.At;
        Verb join=mode==WarMode.Duel?Verb.Duel:Verb.JoinBridge;
        realm.Submit(a,new(new(default,default,Number:1),new(join,Index:War.West,Build:Loadout.Template(1))));
        realm.Submit(b,new(new(default,default,Number:1),new(join,Index:War.East,Build:Loadout.Template(2))));
        realm.Step();
        Test(a.InBattle && a.Body.Build==Loadout.Template(1) && a.Body.Hp==a.Body.MaxHp,"pvp preset");
        Test(b.InBattle && b.Body.Build==Loadout.Template(2) && b.Body.At.X>0,"opposite team");
        Test(a.Data.Timers[1]==117 && a.Data.Health==477 && a.Data.Position==origin,"adventure stash");
        var gate=realm.Match!;
        for(int i=1;i<20000 && realm.Match!=null;i++)
        {
            void Play(Player p)
            {
                var move=actors?Tactics.Objective(realm.Sim,p.Body,mode,p.Seat,seed):default;
                realm.Submit(p,new(move with {Number=p.Ack+1},i==13?new(Verb.Service):default));
            }
            Play(a);Play(b);
            realm.Step();
            if(realm.Match==null)break;
            if(i%30==0)
            {
                Test(!a.Body.Split && a.Casting==null && b.Casting==null && a.Data.Build.Points==0,"no pve advantages");
                Test(a.Body.TravelBoost==1 && b.Body.TravelBoost==1 && b.Body.NoticeScale==1 &&
                    b.Data.Blessing==0 && b.EscortEnd==0 && b.Body.Stride==1,"no personal aids");
                if(gate.Launched)Test(gate.Entries.Count==gate.Needed*2,"full roster");
            }
            if(i==32 && mode==WarMode.Bridge)
            {
                realm.Leave(b);realm.Step();
                // Reconnect through the original ticket in a dedicated network
                // test. Here verify that a missing player doesn't stop combat.
                if(b.Online)throw new Exception("leave ignored");
                b=realm.Enter(bTicket,"Hajo",Kind.Kael);
            }
            int value=gate.Left*71+gate.Right*313+gate.Control;
            foreach(var p in gate.Entries)
            {
                var u=p.Body;
                value=unchecked(value*47+u.Hp*19+u.Stunned+(int)(u.At.X*1000)+(int)(u.At.Y*1000)*7+(int)u.Action.Slot);
            }
            traces.Add(value);
        }
        Test(realm.Report?.Winner>0 && realm.Match==null && !a.InBattle,"round ended");
        var report=realm.Report!;
        // Coming home on a beat of the recovery already heals once.
        int home=a.Body.Hp;
        Test(home==477 || realm.Sim.Now%30==0 && home is >477 and <=507,"restore health");
        Test(a.Body.At==origin && a.Body.Build.Points==0 &&
            a.Body.Timers[1]==117 && a.Data.Services[1]==9500,"restore stats and cooldowns");
        Test(realm.Data.Stories.Count==1 && realm.Data.ActiveMatch==0,"one entry");
        var reboot=new Realm(store);
        var saved=reboot.Enter(key,"Ines",Kind.Iven);
        Test(reboot.Report?.Id==report.Id && (saved.Data.Health==477 || saved.Data.Health==home) && saved.Data.Versus==Loadout.Template(1),"report after restart");
        Console.WriteLine($"{mode} victory={report.Winner} ticks={report.Ticks} control={report.Left}/{report.Right} reason={report.Reason} players={report.Lines.Length} bots={report.Lines.Count(x=>x.Bot)} dmg={report.Lines.Sum(x=>x.Damage)}");
        return report;
    }
    static void CheckOvertime()
    {
        using var db=new Archive(":memory:");
        var round=new Realm(db){LobbyTicks=2};
        for(int i=0;i<8;i++)
        {
            var p=round.Enter(Identity(),"Wache "+i,Kind.Kael);
            round.Submit(p,new(new(default,default,Number:1),new(Verb.JoinBridge,Index:i<4?War.West:War.East)));
        }
        round.Step();var war=round.Match!;
        for(int i=0;i<War.PracticeLimit+8;i++)round.Step();
        Test(round.Report==null && war.Left==0 && war.Right==0,"overtime at tie");
        var a=war.Entries[0].Body;
        a.At=War.Center;round.Step();
        Test(round.Report is {Winner:War.West,Left:1},"first uncontested tick resolves");
        var first=round.Report!.Id;
        var b=war.Entries[1];
        round.Submit(b,new(new(default,default,Number:b.Ack+1),new(Verb.JoinBridge,Index:War.East)));
        round.Step();
        Test(round.Data.ActiveMatch!=first && round.Data.ActiveMatch>0,"unique follow-up");
        var after=new Realm(db);var again=new Realm(db);
        Test(after.Data.ActiveMatch==0 && after.Data.Stories.Count==2 && again.Data.Stories.Count==2 &&
             after.Data.Stories[^1].Title=="Abgebrochen","cancellation recorded only once");
    }
    public static void BridgeTests()
    {
        int initial=checks;
        var first=new List<int>();var after=new List<int>();
        var report=ExerciseBridge(false,first);
        var buffed=ExerciseBridge(true,after);
        Test(first.SequenceEqual(after) && report.Winner==buffed.Winner,"same combat every tick with and without help");
        Test(Math.Max(report.Left,report.Right)==1800 || report.Ticks>=18000,"victory condition");
        int total=first.Count;
        var duel=ExerciseBridge(false,[],WarMode.Duel);
        Test(duel.Lines.Sum(s=>s.Damage)>0,"duel uses combat");
        first.Clear();after.Clear();
        ExerciseBridge(false,first,WarMode.Duel);
        ExerciseBridge(true,after,WarMode.Duel);
        Test(first.SequenceEqual(after),"same duel every tick with and without travel bonuses");
        CheckOvertime();
        Console.WriteLine($"OK  {checks-initial} bridge checks. Matched states on {total} bridge + {first.Count} duel steps.");
    }
}
