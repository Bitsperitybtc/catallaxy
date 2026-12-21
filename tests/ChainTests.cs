using System;
using System.Collections.Generic;
using System.Linq;
using Catallaxy.World;
using V=System.Numerics.Vector2;

static partial class Checks
{
    public static void ChainTests(bool trace=false)
    {
        int count=0;
        void Need(bool condition,string detail){count++;if(!condition)throw new Exception(detail);}
        foreach(int variant in new[]{0,1,2,3,4,5,6,7,8,9})
        {
            Practice room=new(Kind.Kael,Loadout.Template(0),Exercise.Chain);
            var lesson=room.Chain!;
            var kael=room.Me;
            var target=room.Rival;
            for(int t=1;t<=564;t++)
            {
                var before=lesson.Step;
                Slot key=t switch {
                    56=>Slot.E,119 when variant!=2=>Slot.E,172=>Slot.Q,191 when variant==3=>Slot.W,
                    215 when variant is not (3 or 4)=>Slot.W,252 when variant!=5=>Slot.D,
                    290 when variant!=6=>Slot.Q,384 when variant!=7=>Slot.F,
                    _=>Slot.None};
                var aim=variant switch {
                    1 when key==Slot.E=>new V(-7,-8),8 when key==Slot.D=>new V(-9,2),
                    9 when t==290=>new V(11,-4),_=>target.At
                };
                room.Step(new(default,aim,key,Number:t,Selected:target.Id));
                if(trace && variant==0 && (lesson.Step!=before || key!=Slot.None || room.Battle.Events.Count>0))
                    Console.WriteLine($"{t} {lesson.Step} {key} {kael.LastAttempt.Result} at={kael.At} vs={target.At} {kael.Action.Slot}/{kael.Action.Step} {string.Join(",",room.Battle.Events.Select(f=>$"{f.Spark}/{f.Actor}"))}");
                if(lesson.Ended)break;
            }
            if(trace)Console.WriteLine($"lesson {variant} {lesson.Step} {lesson.Passed} {lesson.Message}");
            if(variant==0)
            {
                Need(lesson.Step==Beat.Clear,"complete "+lesson.Step+" "+lesson.Message);
                Need(room.Commands.Count==7,"seven actions");
                Need(room.Commands.All(a=>a.Result==Outcome.Started && a.Arrived==a.Started),"direct");
                Need(kael.Stats.Parries==1 && kael.Hp==kael.MaxHp && !lesson.Flying,"counter");
            }
            else
            {
                Need(lesson.Step==Beat.Miss,"failure not signalled on "+variant+" "+lesson.Step);
                int progress=variant switch {1=>0,2=>1,3 or 4=>3,5 or 8=>4,6 or 9=>5,_=>6};
                Need(lesson.Passed==progress && lesson.Message.Length>0,"incorrect stage "+variant+" "+lesson.Message);
            }
        }
        Console.WriteLine($"CHAIN_OK checks={count} steps=7 negative=9");
    }
}
