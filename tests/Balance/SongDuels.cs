#nullable enable
using System;
using Catallaxy.World;
internal static partial class Checks
{
    internal static void SongDuels(int offset=0)
    {
        int initial=checks;
        int returned=0,held=0,opened=0,seed=0,canons=0,duets=0,beats=0,accented=0,conducted=0,aimed=0;
        int walking=0,total=0,wins=0,denied=0,shots=0,ruptures=0,ticks=0,care=0,resisted=0,dmg=0;
        int[] won=new int[3],rounds=new int[3],time=new int[3],rests=new int[3];
        for(int foe=0;foe<Catalog.Available;foe++)
        {
            if(foe==(int)Kind.Sera)continue;
            int local=0,avoided=0;
            for(int i=0;i<24;i++)
            {
                var player=new Challenger(Kind.Sera,Loadout.Template(i%3),(Approach)(i%2),35791+offset+i*23+foe*271);
                var other=new Challenger((Kind)foe,Loadout.Template((i/3)%3),(Approach)((i/2)%2),17519+offset+i*11+foe*13);
                bool west=(i&4)==0;
                var duel=west?new TrialDuel(player,other,true):new TrialDuel(other,player,true);
                var hero=west?duel.West:duel.East;
                var enemy=west?duel.East:duel.West;
                int flower=-200,anchor=-200,recall=-200,step=0,directed=-200,attempt=0;
                while(!duel.Over)
                {
                    int scheduled=Battle.NextPulse(hero,duel.Sim.Now+1);
                    duel.Step();ticks++;time[i%3]++;
                    if(enemy.Rooted>duel.Sim.Now)rests[i%3]++;
                    if(hero.LastAttempt.Number!=attempt)
                    {
                        attempt=hero.LastAttempt.Number;
                        if(hero.LastAttempt.Result is not (Outcome.Buffered or Outcome.Started))denied++;
                    }
                    if(hero.Action is {Slot:Slot.Q or Slot.W,Landed:false} && hero.At!=hero.Prev)walking++;
                    foreach(var f in duel.Sim.Events)
                    {
                        if(f.Actor!=hero.Id)continue;
                        switch(f.Spark)
                        {
                            case Spark.Cast when f.Slot==Slot.Q && f.Amount!=48:shots++;break;
                            case Spark.Burst when f.Slot==Slot.E:anchor=f.Tick;break;
                            case Spark.RecallBell:
                                Test(f.Tick-anchor<Battle.ReturnWindow+13,$"return within window and travel {foe}/{i} anchor={anchor} recall={f.Tick} slot={hero.Action.Slot} step={hero.Action.Step} start={hero.Action.Start} impact={hero.Action.Impact} now={duel.Sim.Now}");
                                recall=f.Tick;returned++;break;
                            case Spark.PerfectReturn:
                                Test(f.Tick==recall && f.Amount<=34,"binding has a corresponding bell");
                                held++;break;
                            case Spark.Sow:seed++;flower=f.Tick;break;
                            case Spark.Daybreak:
                                Test(f.Tick-flower is >=0 and <Battle.FlowerLife,"each flower only opens once");
                                flower=-200;opened++;break;
                            case Spark.Canon when f.Amount>0:canons++;break;
                            case Spark.Harmony:duets++;break;
                            case Spark.BreakVoice when f.Amount>0:ruptures++;break;
                            case Spark.Windup when f.Slot==Slot.R:directed=-200;break;
                            case Spark.Conduct:
                                conducted++;
                                Test(scheduled!=step && scheduled-f.Tick>=Battle.ConductLock &&
                                    (hero.DirectedBeat==scheduled || hero.Action.Slot!=Slot.R && (hero.Stunned>f.Tick || !hero.Alive)) &&
                                    f.Direction.LengthSquared()<=Battle.ConductRange*Battle.ConductRange+.001f,$"choir aim once per beat {foe}/{i} t={f.Tick} next={hero.DirectedBeat} last={step} delta={f.Direction} slot={hero.Action.Slot} interrupt={hero.Stunned}");
                                step=scheduled;
                                if(f.Amount>0){directed=f.Tick;aimed++;}
                                break;
                            case Spark.Burst when f.Slot==Slot.R:beats++;break;
                            case Spark.Anthem:
                                Test(f.Tick==step && f.Tick-directed is >=Battle.ConductLock and <=Battle.ConductStart,"accent at the real pulse");
                                accented++;break;
                        }
                    }
                }
                var play=new TrialDuel(duel.Tape!);
                while(!play.Over)play.Step();
                Test(duel.State==play.State,"cantata duel replays");
                if(duel.Winner==(west?1:-1)){local++;wins++;won[i%3]++;}
                care+=hero.Stats.Healing;resisted+=hero.Stats.Absorbed;dmg+=hero.Stats.Damage;
                if(duel.Sim.Now>=2700)avoided++;
                total++;rounds[i%3]++;
            }
            Console.WriteLine($"SONG_PAIR Sera {(Kind)foe} rounds=24 wins={local} long={avoided}");
        }
        Console.WriteLine($"SONG_TIME offset={offset} ticks={ticks} affected={string.Join('/',rests)} totals={string.Join('/',time)}");
        Console.WriteLine($"SONG_RIVALS trials={total} wins={wins} builds={string.Join('/',won)} samples={string.Join('/',rounds)} denied={denied} walking={walking}");
        Console.WriteLine($"SONG_HITS first={shots} echoes={canons} harmony={duets} flowers={seed} blooms={opened} recalls={returned} roots={held} cancels={ruptures} pulses={beats} adjustments={conducted} strong={aimed} accents={accented} heal={care} blocked={resisted} damage={dmg} checks={checks-initial}");
        Test(total==168 && opened<=seed && held<=returned && accented<=aimed && accented<=beats,"correct song totals");
        Test(walking>0 && opened>0 && held>0 && returned>held && conducted>0 && accented>0 && canons>0 &&
            duets>0 && ruptures>0,"all parts of the song exercised");
    }
}
