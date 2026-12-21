using System;
using System.Linq;
using Catallaxy.World;
using V=System.Numerics.Vector2;

internal static partial class Checks
{
    internal static void Chimes(int seed=201,bool defend=false)
    {
        CourtPath.WarmUp();
        using var store=new Archive(":memory:");
        string town=Identity();
        string attacker="Wolkenschilde",defender="Distelfalken";
        for(int i=1;i<=2;i++)
        {
            var play=new SiegeReplay(store,i==1?201:seed,false,Strategy.Wheels,Strategy.Bridge,1,attacker,defender);
            var w=play.World;
            Test(play.War.LeftName==attacker && play.War.RightName==defender,"guilds occupy their own sides");
            if(i==2)Test(w.Data.Defenders==defender,"previous winner defends");
            while(!play.War.Launched)play.Next();
            var villager=w.Enter(town,"Liora",Kind.Liora);
            int last=-1,who=-1;
            while(w.Match!=null)
            {
                if(w.Match.Fort?.View().Bell is {} ring)
                {
                    if(last!=ring.Start){last=ring.Start;who=ring.Id;}
                }
                play.Next();
            }
            var roster=play.War.Entries;
            var striker=roster.SingleOrDefault(p=>p.Body.Id==who);
            var report=w.Report!;
            var flag=w.Data.Banner;
            var state=Wire.Read([..Wire.Public(w,[]),..Wire.Private(villager)]);
            Console.WriteLine($"ROUND {i} start={play.War.Start} end={w.Time} victory={flag} ticks={report.Ticks} bell={last} striker={striker?.Body.Kind} seat={striker?.Seat} participant={roster[0].Body.Kind} visitor={villager.Body.Id}/{villager.Body.At}");
            bool held=i==2 && defend;
            string expected=held?defender:attacker;
            Test(report.Winner==(held?War.East:War.West) && flag==expected && last>0 &&
                (held?report.Ticks==Siege.Limit:w.Time-last==480),"expected side and end of channel");
            Test(state.People.BellTick==w.Time && state.People.Defenders==expected && state.People.Banner==expected,"news in town");
            Test(state.People.Stories.Count(x=>x.Event==report.Id)==1 && state.People.Arena==null && !villager.InBattle,"noncombatant sees final result");
            Test(state.People.Report?.Lines.Length==32 && state.People.Report.Lines.Count(x=>x.Bot)==30,"full reconstitution");
            Test(store.Read().LastSiege?.Id==report.Id && store.Read().BellTick==w.Time,"bell persisted");
            for(int j=0;j<288;j++)play.Next();
            w.Save();
            if(!held)(attacker,defender)=(defender,attacker);
        }
        var again=new Realm(store);
        var witness=again.Enter(town,"Liora",Kind.Liora);
        var scene=Wire.Inspect(again,witness);
        Test(scene.People.Banner==defender && scene.People.Stories.Count(x=>x.Title==War.Name(WarMode.Siege))==2,"two visits from same witness");
        Test(scene.Sim.Now-scene.People.BellTick==288,"return does not restart the music");
        Console.WriteLine("BELL_OK Twice in Brückenhain.");
    }
}
