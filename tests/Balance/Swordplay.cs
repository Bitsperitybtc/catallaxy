#nullable enable
using System;
using Catallaxy.World;
internal static partial class Checks
{
    internal static void SteelDuels()
    {
        int initial=checks;
        int returns=0,landed=0,hooks=0,pulls=0,early=0,angles=0,judged=0,full=0,damage=0,repeated=0;
        int flags=0,back=0,starts=0,held=0,count=0,wins=0;
        for(int foe=1;foe<Catalog.Available;foe++)
        {
            int won=0;
            for(int i=0;i<24;i++)
            {
                var sword=new Challenger(Kind.Kael,Loadout.Template(i%3),(Approach)(i%2),34191+i*23+foe*271);
                var other=new Challenger((Kind)foe,Loadout.Template((i/3)%3),(Approach)((i/2)%2),17519+i*11+foe*13);
                bool west=(i&4)==0;
                var duel=west?new TrialDuel(sword,other,true):new TrialDuel(other,sword,true);
                var hero=west?duel.West:duel.East;
                int pulled=-999,rupture=-999,armed=-999;
                while(!duel.Over)
                {
                    duel.Step();
                    foreach(var f in duel.Sim.Events)
                    {
                        if(f.Actor!=hero.Id)continue;
                        if(f.Spark==Spark.Capture){held++;armed=f.Tick;}
                        bool echo=f.Slot==Slot.W || hero.Build.Technique(f.Slot)==1;
                        if(f.Spark==Spark.Cast && echo)
                        {
                            returns++;
                            Test(f.Tick-armed>=7 && f.Tick-armed<Battle.ReturnTicks+7,"aim within counter window");
                            armed=-999;
                        }
                        if(f.Spark==Spark.Contact && echo && f.Step==(int)ActionStep.Follow)landed++;
                        if(f.Spark==Spark.Chain && f.Slot==Slot.E)hooks++;
                        if(f.Spark==Spark.Lunge && f.Slot==Slot.E){pulls++;pulled=f.Tick;}
                        if(f.Spark==Spark.Rush)
                        {
                            early++;
                            Test(f.Tick-pulled==12,"real landing strike");
                        }
                        if(f.Spark==Spark.Crossstep)angles++;
                        if(f.Spark==Spark.Burst && f.Slot==Slot.R)starts++;
                        if(f.Spark==Spark.Oath){if(f.Amount>0)flags++;else back++;}
                        if(f.Spark==Spark.Verdict)
                        {
                            if(f.Amount==4)
                            {
                                repeated++;
                                Test(f.Tick-rupture==17,"response window survives the replay");
                            }
                            else
                            {
                                judged++;
                                if(f.Amount==3){full++;rupture=f.Tick;}
                            }
                        }
                        if(f.Spark==Spark.Contact && f.Slot==Slot.R)damage++;
                    }
                }
                var play=new TrialDuel(duel.Tape!);
                while(!play.Over)play.Step();
                Test(duel.State==play.State,"sword duel replays");
                if(duel.Winner==(west?1:-1)){won++;wins++;}
                count++;
            }
            Console.WriteLine($"STEEL_PAIR Kael {(Kind)foe} rounds=24 wins={won}");
        }
        Console.WriteLine($"STEEL_RIVALS trials={count} wins={wins} catches={held} returns={returns} hit={landed} hooks={hooks} pulls={pulls} early={early} angles={angles}");
        Console.WriteLine($"STEEL_OATH starts={starts} finishers={judged} complete={full} rupture={repeated} hits={damage} standards={flags} retreat={back} checks={checks-initial}");
        Test(returns>0 && landed>0 && early>0 && angles>0 && full>=repeated && repeated>0 &&
            judged>=full && damage>0 && flags>=back && back>0,"new follow-ups present in real duels");
    }
}
