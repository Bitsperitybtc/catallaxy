#nullable enable
using System;
using System.IO;
using System.Linq;
using Catallaxy.World;
using V=System.Numerics.Vector2;

internal static partial class Checks
{
    static void AnonymousBanner()
    {
        using var store=new Archive(":memory:");
        var realm=new Realm(store){SiegeLobbyTicks=3};
        Player Join(string name)=>realm.Enter(Identity(),name,Kind.Kael);
        void Send(Player p,Request req)=>realm.Submit(p,new(new(default,default,Number:p.Ack+1),req));
        var solo=Join("Allein");
        Send(solo,new(Verb.JoinSiege,Index:War.West));
        for(int i=0;i<8;i++)realm.Step();
        // Time expiration is covered separately below. Here isolate
        // banner ownership from the actual outcome of the battle.
        realm.Match!.Start=realm.Time-Siege.Limit+1;
        realm.Step();
        Test(store.Read().Banner==War.SideName(War.East) && store.Read().Defenders=="","neutral flag reserves no seats");
        realm=new Realm(store){SiegeLobbyTicks=6};
        var next=Join("Alt");
        Send(next,new(Verb.CreateGuild,Text:"Wächter"));realm.Step();
        Send(next,new(Verb.JoinSiege,Index:War.East));realm.Step();
        Test(next.InBattle && realm.Match?.RightName=="Wächter","a guild can defend after a neutral victory");
    }
    static void CheckBanner()
    {
        using var store=new Archive(":memory:");
        var realm=new Realm(store){SiegeLobbyTicks=5};
        var keys=Enumerable.Range(0,32).Select(_=>Identity()).ToArray();
        Player[] Connect()=>keys.Select((key,i)=>realm.Enter(key,"Rabe "+i,i%2==0?Kind.Kael:Kind.Liora)).ToArray();
        var crew=Connect();
        static void Send(Realm r,Player p,Request req)=>r.Submit(p,new(new(default,default,Number:p.Ack+1),req));
        void Step(int n=1){for(int i=0;i<n;i++)realm.Step();}
        for(int i=0;i<32;i++)
            Send(realm,crew[i],new(i%16==0?Verb.CreateGuild:Verb.JoinGuild,Text:i<16?Dawn:Dusk));
        Step();
        foreach(var p in crew)Send(realm,p,new(Verb.JoinSiege,Index:War.West));
        Step();
        Test(realm.Match!.Entries.Count==16 && !crew[16].InBattle,"opposing guild may not exceed quota");
        foreach(var p in crew.Skip(16))Send(realm,p,new(Verb.JoinSiege,Index:War.East));
        var war=realm.Match!;
        Step(war.Start-realm.Time);
        Test(war.Launched && war.Entries.Count==32 && !war.Entries.Any(p=>p.Bot),"full waiting room");
        long savedAtStart=realm.Saves;
        var a=crew[0];var b=crew[1];var d=crew[16];
        var shielded=a.Body;
        a.Body.Hp=0;a.Body.LostAt=realm.Time;
        b.Body.Hp=0;b.Body.LostAt=realm.Time;
        Send(realm,a,new(Verb.Reinforce,war.Id,2));Step();
        Test(a.Reinforce==2 && !a.Body.Alive,"dead member chooses return");
        Step(war.Start+Siege.Wave-realm.Time-1);
        Test(!a.Body.Alive && !b.Body.Alive,"wait for wave");
        Step();
        Test(a.Body.Alive && b.Body.Alive && shielded.SpawnTick==b.Body.SpawnTick &&
             shielded.Safe-realm.Time==Siege.Grace && a.Reinforce==2,"shared wave");
        Test(!realm.Sim.Hit(d.Body,shielded,120) && shielded.Hp==shielded.MaxHp,"spawn immunity");
        realm.Submit(a,new(new(default,shielded.At+V.UnitX*2,Slot.Q,Number:a.Ack+1)));
        Step();
        Test(shielded.Safe<=realm.Time && b.Body.Safe>realm.Time,"attack consumes spawn protection");
        Step(Siege.Grace);
        Test(b.Body.Safe<=realm.Time,"spawn protection ends automatically");
        b.Body.Hp=0;b.Body.LostAt=realm.Time;
        Step(war.Start+2*Siege.Wave-realm.Time-3);
        a.Body.Hp=0;a.Body.LostAt=realm.Time;Step(3);
        Test(!a.Body.Alive && b.Body.Alive && Siege.UntilWave(realm.Time,war.Start,a.Body.LostAt)==Siege.Wave,"last-second fall waits one wave");
        Step(war.Start+Siege.Limit-1-realm.Time);
        Test(realm.Report==null && realm.Match!=null,"whole deadline");
        Test(realm.Saves==savedAtStart && store.Read().ActiveMatch==war.Id,"no idle checkpoint while the entire roster fights");
        var visitor=realm.Enter(Identity(),"Eibe",Kind.Iven);
        // Joining on the last tick must not defer either event past the victory.
        var key=visitor.Data.Id;
        Step();
        var saved=store.Read();
        Test(saved.Heroes.Values.Any(h=>h.Id==key),"concurrent visitor saved");
        var report=saved.Report!;
        Test(report.Id==war.Id && report.Ticks==72000 && report.Winner==War.East && report.Fort is
            {Small:false,TotalWaves:3,DeathsAtSpawn:1,RamAt:-1,LocksAt:-1} && saved.Banner==Dusk &&
            saved.Defenders==Dusk && saved.ActiveMatch==0,"defense by exact deadline "+report.Fort);
        var outside=Wire.Read([..Wire.Public(realm,[]),..Wire.Private(visitor)]);
        Test(saved.BellTick==realm.Time && outside.People.BellTick==saved.BellTick &&
            outside.People.Banner==Dusk,"the village sees the end of the siege in the same step");
        bool duplicate=false;int count=store.Count;
        try
        {
            var forged=store.Read();forged.Banner=Dawn;
            store.Save(forged,[new(report.Id,"result",0,realm.Time)]);
        }
        catch(IOException){duplicate=true;}
        Test(duplicate && store.Count==count && store.Read().Banner==Dusk && store.Integrity=="ok","duplicate result aborts whole write");
        realm=new Realm(store){SiegeLobbyTicks=6};crew=Connect();
        Test(realm.Data.Banner==Dusk && realm.Data.LastSiege?.Id==war.Id &&
             realm.Data.Stories.Single(x=>x.Event==war.Id).Detail.Contains(Dusk),"victor at restart");
        Send(realm,crew[16],new(Verb.JoinSiege,Index:War.West));Step();
        Test(realm.Match==null && !crew[16].InBattle,"champion cannot attack itself");
        Send(realm,crew[0],new(Verb.JoinSiege,Index:War.West));
        Send(realm,crew[1],new(Verb.JoinSiege,Index:War.East));
        Send(realm,crew[16],new(Verb.JoinSiege,Index:War.East));Step();
        var next=realm.Match!;
        Test(next.RightName==Dusk && next.LeftName==Dawn && !crew[1].InBattle && crew[16].InBattle,"reserved defense, unique side");
        Step(6);
        Test(next.Entries.Count(x=>x.Bot)==30 && next.Launched,"two people plus thirty");
        int tick=realm.Time;
        realm=new Realm(store);
        var story=realm.Data.Stories.Single(x=>x.Event==next.Id);
        Test(story.Title=="Abgebrochen" && realm.Data.Defenders==Dusk && realm.Report?.Id==war.Id &&
             realm.Data.LastSiege?.Id==war.Id && realm.Data.ActiveMatch==0 && realm.Match==null,"interrupted siege cancelled");
        realm=new Realm(store);
        Test(realm.Data.BellTick==saved.BellTick,"aborted war cannot re-trigger the victory bell");
        Test(realm.Data.Stories.Count(x=>x.Event==next.Id)==1 && realm.Data.Banner==Dusk,"idempotent recovery");
        Console.WriteLine($"DEFENSE_OK {report.Ticks} ticks  {report.Id} {Dusk}  committed once, restart. Next {next.Id} abandoned t={tick} and annulled once.");
    }
}
