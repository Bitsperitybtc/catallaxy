#nullable enable
using System;
using Catallaxy.World;
internal static partial class Checks
{
    internal static void LoomDuels(int offset=0)
    {
        int initial=checks;
        int bent=0,echoes=0,extra=0,landed=0,pins=0,swivels=0,turned=0,casts=0,bursts=0,dome=0,breaks=0;
        int walking=0,total=0,wins=0,denied=0,shots=0,lines=0;
        int slowed=0,ticks=0;
        int[] won=new int[3],rounds=new int[3];
        for(int foe=0;foe<Catalog.Available;foe++)
        {
            if(foe==(int)Kind.Iven)continue;
            int local=0;
            for(int i=0;i<24;i++)
            {
                var mage=new Challenger(Kind.Iven,Loadout.Template(i%3),(Approach)(i%2),35791+offset+i*23+foe*271);
                var other=new Challenger((Kind)foe,Loadout.Template((i/3)%3),(Approach)((i/2)%2),17519+offset+i*11+foe*13);
                bool west=(i&4)==0;
                var duel=west?new TrialDuel(mage,other,true):new TrialDuel(other,mage,true);
                var hero=west?duel.West:duel.East;
                int newShot=-1,charged=-1,loaded=0,power=0,release=-1,shatter=-1,warning=-1,attempt=0;
                while(!duel.Over)
                {
                    duel.Step();ticks++;
                    if((west?duel.East:duel.West).Slow>duel.Sim.Now)slowed++;
                    if(hero.LastAttempt.Number!=attempt)
                    {
                        attempt=hero.LastAttempt.Number;
                        if(hero.LastAttempt.Result is not (Outcome.Buffered or Outcome.Started))denied++;
                    }
                    if(hero.Action is {Slot:Slot.Q or Slot.W,Landed:false} && hero.At!=hero.Prev)walking++;
                    foreach(var f in duel.Sim.Events)
                    {
                        if(f.Actor!=hero.Id)continue;
                        if(f.Spark==Spark.Windup && f.Slot==Slot.Q && f.Step==0)shots++;
                        if(f.Spark==Spark.Refraction){bent++;charged=f.Tick;power=f.Amount;}
                        // Catching an arrow and refracting our own travelling shard
                        // can give two separate casts. Spend each charge at windup.
                        if(f.Spark==Spark.Windup && f.Slot==Slot.Q && f.Step==(int)ActionStep.Follow)
                        {
                            Test(charged>=0 && f.Tick-charged<Battle.PrismLifetime,"fresh follow-up");
                            loaded=power;release=f.Tick+5;charged=-1;
                        }
                        if(f.Spark==Spark.Reprise)
                        {
                            echoes++;newShot=f.Tick;
                            if(f.Amount==79)extra++;
                            Test(release==f.Tick && f.Amount==loaded,"committed echo power");
                            release=-1;
                        }
                        if(f.Spark==Spark.Pin)
                        {
                            pins++;
                            Test(newShot>0 && f.Tick-newShot<=19 && f.Amount<=32,"earned bind");
                        }
                        if(f.Spark==Spark.Chain && f.Slot==Slot.E)
                        {
                            if(f.Step==(int)ActionStep.Follow)swivels++;
                            else lines++;
                        }
                        if(f.Spark==Spark.Windup && f.Slot==Slot.R)
                        {
                            if(f.Step==(int)ActionStep.Follow)shatter=f.Tick;
                            else {casts++;warning=f.Tick;}
                        }
                        if(f.Spark==Spark.Collapse)
                        {
                            breaks++;
                            Test(shatter>0 && f.Tick-shatter==22,"shatter window");
                        }
                        if(f.Spark==Spark.Burst && f.Slot==Slot.R && f.Amount==0 && hero.Build.C==4)dome++;
                        if(f.Spark!=Spark.Contact)continue;
                        if(f.Slot==Slot.E && f.Step==(int)ActionStep.Follow)turned++;
                        if(f.Slot==Slot.Q && f.Step==(int)ActionStep.Follow)landed++;
                        if(f.Slot==Slot.R)
                        {
                            bursts++;
                            if(hero.Build.A==4)Test(f.Tick-warning is 74 or 75,"full warning for the meteor");
                        }
                    }
                }
                var play=new TrialDuel(duel.Tape!);
                while(!play.Over)play.Step();
                Test(duel.State==play.State,"loom duel replays");
                if(duel.Winner==(west?1:-1)){local++;wins++;won[i%3]++;}
                total++;rounds[i%3]++;
            }
            Console.WriteLine($"LOOM_PAIR Iven {(Kind)foe} rounds=24 wins={local}");
        }
        Test(total==168 && walking>0 && pins>0 && landed>=pins && echoes>extra && extra>0 &&
             turned>0 && swivels>0 && bursts>0 && dome>=breaks && breaks>0,"all runic decisions exercised");
        Console.WriteLine($"LOOM_SLOW offset={offset} ticks={ticks} affected={slowed} fraction={(double)slowed/ticks:F3}");
        Console.WriteLine($"LOOM_RIVALS trials={total} wins={wins} builds={string.Join('/',won)} samples={string.Join('/',rounds)} denied={denied} walking={walking}");
        Console.WriteLine($"LOOM_HITS first={shots} refracted={bent} fired={echoes} charged={extra} hit={landed} pins={pins} lines={lines} swivels={swivels} turned={turned} ult={casts} impact={bursts} domes={dome} broken={breaks} checks={checks-initial}");
    }
}
