#nullable enable
using System;
using Catallaxy.World;
using V=System.Numerics.Vector2;

internal static partial class Checks
{
    internal static void WindDuels()
    {
        int initial=checks;
        int air=0,gold=0,cross=0,aim=0,crossesFromAir=0,count=0;
        for(int foe=0;foe<Catalog.Available;foe++)
        {
            if(foe==(int)Kind.Liora)continue;
            int wins=0;
            for(int i=0;i<16;i++)
            {
                var archer=new Challenger(Kind.Liora,i%3==0?CombatLesson.Build(Kind.Liora):Loadout.Template(i%3-1),
                    (Approach)(i%2),784403+i*3+foe*71);
                var other=new Challenger((Kind)foe,Loadout.Template(i%3),(Approach)((i/2)%2),70313+i*5+foe*19);
                bool west=(i&4)==0;
                var duel=west?new TrialDuel(archer,other,true):new TrialDuel(other,archer,true);
                var hero=west?duel.West:duel.East;
                int fired=-100;
                while(!duel.Over)
                {
                    duel.Step();
                    foreach(var f in duel.Sim.Events)
                    {
                        if(f.Actor!=hero.Id)continue;
                        if(f.Spark==Spark.Crosscut)
                        {
                            cross++;
                            if(f.Slot==Slot.Q && f.Tick-fired<=29)crossesFromAir++;
                        }
                        if(f.Spark==Spark.Reaim)
                        {
                            aim++;
                            Test(hero.Action.Impact-f.Tick>=Battle.FinalAim,"rival waits for visible change before final lock");
                        }
                        if(f is {Spark:Spark.Cast,Slot:Slot.Q,Step:(int)ActionStep.Airshot})
                        {
                            Test(hero.Action.Slot==Slot.E && hero.Action.Start<f.Tick && hero.Action.End>=f.Tick,"volley in real air time");
                            if(hero.Action.Charge==100)gold++;
                            air++;
                            fired=f.Tick;
                        }
                    }
                }
                var play=new TrialDuel(duel.Tape!);
                while(!play.Over)play.Step();
                Test(duel.State==play.State,"rival movement replays exactly");
                if(duel.Winner==(west?1:-1))wins++;
                count++;
            }
            Console.WriteLine($"WIND_PAIR Liora {(Kind)foe} rounds=16 wins={wins}");
        }
        Console.WriteLine($"WIND_RIVALS trials={count} jumps={air} perfect={gold} corrections={aim} crosses={cross} airborne_crosses={crossesFromAir} checks={checks-initial}");
        Test(air>0 && gold>0 && aim>0 && crossesFromAir>0 && cross>=crossesFromAir,"new attacks present in full duels");
    }
}
