using System;
using System.Linq;
using Catallaxy.World;
internal static partial class Checks
{
    public static void Treks(bool verbose,Kind? only=null)
    {
        for(int i=0;i<Catalog.Available;i++)
        {
            if(only!=null && (int)only!=i)continue;
            using var db=new Archive(":memory:");
            var world=new Realm(db);world.SeedProvince();
            var ticket=Identity();
            var hero=world.Enter(ticket,((Kind)i).ToString(),(Kind)i);
            var route=new Trek();
            int jumps=0,turned=0,pinned=0,perfect=0;
            int refracted=0,echoes=0,pins=0,lines=0,crashes=0,breaks=0;
            int rush=0,seal=0,verdict=0,returning=0;
            int bloom=0,bells=0,bind=0,conduct=0,wave=0,cantorSteps=0;
            if(verbose)route.Log=Console.WriteLine;
            for(int t=1;t<=46000 && !route.Done;t++)
            {
                var message=route.Decide(Wire.Inspect(world,hero));
                world.Submit(hero,new(message.Command with {Number=t},message.Request));
                world.Step();
                if(hero.Body.Kind==Kind.Kael)
                    foreach(var f in world.Sim.Events)
                        if(f.Actor==hero.Body.Id)
                        {
                            if(f.Spark==Spark.Rush)rush++;
                            if(f.Spark==Spark.Seal)seal++;
                            if(f.Spark==Spark.Verdict && f.Amount!=4)verdict++;
                            if(f.Spark==Spark.Capture)returning++;
                        }
                if(hero.Body.Kind==Kind.Sera)
                {
                    if(hero.Body.Action is {Slot:Slot.Q or Slot.W,Landed:false} && hero.Body.Prev!=hero.Body.At)cantorSteps++;
                    foreach(var f in world.Sim.Events)
                        if(f.Actor==hero.Body.Id)
                        {
                            if(f.Spark==Spark.Daybreak)bloom++;
                            if(f.Spark==Spark.RecallBell)bells++;
                            if(f.Spark==Spark.PerfectReturn)bind++;
                            if(f.Spark==Spark.Conduct)conduct++;
                            if(f.Spark==Spark.Anthem)wave++;
                        }
                }
                if(hero.Body.Kind==Kind.Iven)
                    foreach(var f in world.Sim.Events)
                        if(f.Actor==hero.Body.Id)
                        {
                            if(f.Spark==Spark.Refraction)refracted++;
                            if(f.Spark==Spark.Reprise)echoes++;
                            if(f.Spark==Spark.Pin)pins++;
                            if(f.Spark==Spark.Collapse)breaks++;
                            if(f.Spark==Spark.Contact && f.Slot==Slot.E)lines++;
                            if(f.Spark==Spark.Contact && f.Slot==Slot.R)crashes++;
                        }
                if(hero.Body.Kind==Kind.Liora)
                    foreach(var f in world.Sim.Events)
                        if(f.Actor==hero.Body.Id)
                        {
                            if(f.Spark==Spark.Feather)pinned++;
                            if(f.Spark==Spark.Crosscut)turned++;
                            if(f is {Spark:Spark.Cast,Slot:Slot.Q,Step:(int)ActionStep.Airshot})
                            {
                                jumps++;
                                if(hero.Body.Action.Charge==100)perfect++;
                            }
                        }
                if(verbose && t%2000==0)Console.WriteLine($"   {t}  {hero.Body.At}  {hero.Body.Hp}  {hero.Hint}");
            }
            world.Save();
            var d=new Realm(db).Enter(ticket,hero.Body.Name,hero.Body.Kind).Data;
            Console.WriteLine($"TREK {i} {hero.Body.Kind} t={world.Time} total={world.Time/60f:F1}s stage={route.Stage} deaths={route.Deaths} at={hero.Body.At} xp={d.Experience} home={d.Home} stones={d.Visited.Count} kills={d.Bestiary.Values.Sum(x=>x.Kills)} species={string.Join(",",d.Bestiary.Keys)}");
            if(hero.Body.Kind==Kind.Liora)
                Console.WriteLine($"WIND_WILD marks={pinned} jumps={jumps} perfect={perfect} crosses={turned}");
            if(hero.Body.Kind==Kind.Kael)
                Console.WriteLine($"STEEL_WILD rushes={rush} seals={seal} verdicts={verdict} catches={returning}");
            if(hero.Body.Kind==Kind.Iven)
                Console.WriteLine($"LOOM_WILD bends={refracted} echoes={echoes} pins={pins} lines={lines} ult={crashes} unleashed={breaks}");
            if(hero.Body.Kind==Kind.Sera)
                Console.WriteLine($"SONG_WILD flowers={bloom} returns={bells} roots={bind} directed={conduct} accents={wave} walk={cantorSteps}");
            Test(route.Done && hero.Body.Alive && d.Home==Stone.Town && d.Visited.Contains(Stone.Ridge),"back from the ridge");
            Test(d.Bestiary.Count>=7 && d.Bestiary[Kind.Matriarch].Kills>=1,"reached the second elite");
        }
    }
}
