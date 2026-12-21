#nullable enable
using System.Linq;
using V=System.Numerics.Vector2;

namespace Catallaxy.World;

// The hint follows the encounter. It never schedules a cast for the player,
// changes a timer, moves the target or substitutes a hit for an input.
public enum Beat : byte { Hook,Follow,First,Guard,Shoulder,Second,Catch,Clear,Miss }

public sealed class ChainLesson
{
    readonly Unit kael,trainer;
    readonly Battle battle;
    public Unit Caster {get;}
    public Beat Step {get;private set;}
    public int Since {get;private set;}
    public int Last {get;private set;}
    public int Passed {get;private set;}
    public string Message {get;private set;}="";
    public bool Ended=>Step is Beat.Clear or Beat.Miss;
    public bool Flying=>battle.Shots.Any(s=>s.Owner==Caster.Id);
    bool fired,launched;
    int due;
    public int Remaining=>System.Math.Max(0,due-battle.Now);

    internal ChainLesson(Practice room)
    {
        kael=room.Me;trainer=room.Rival;battle=room.Battle;
        Caster=battle.Spawn(Kind.Iven,2,new(9.1f,-4.75f));
        Caster.Face=-V.UnitX;
    }
    void Advance(Beat step,int duration=0)
    {
        Step=step;Since=battle.Now;Passed=(int)step;due=duration>0?Since+duration:0;
        if(step==Beat.Clear)Message="Veyras Stoß pariert und Ivens Splitter abgefangen";
    }
    void Fail(string detail)
    {
        Step=Beat.Miss;Since=battle.Now;Message=detail;
    }
    internal void Before()
    {
        // A hit normally gives an idle training dummy a target. Veyra
        // answers the sword strike, not the initial hook.
        if(Step!=Beat.Guard || due!=0)trainer.Target=-1;
        if(Step==Beat.Catch && !fired && battle.Now+1>=due)
        {
            fired=true;Caster.Input=new(default,kael.At,Slot.Q,Number:battle.Now+1,Selected:kael.Id);
        }
    }
    internal void After()
    {
        if(Ended)return;
        int now=battle.Now;
        if(!kael.Alive || !trainer.Alive || !Caster.Alive){Fail("Versuch beendet");return;}
        bool hit=battle.Events.Any(f=>f.Actor==kael.Id && f.Target==trainer.Id && f.Spark==Spark.Contact);
        bool began=kael.LastAttempt is {Result:Outcome.Started} a && a.Started==now;
        if(began)Last=now;
        var swing=kael.Action;
        bool impact=swing.Impact==now;
        switch(Step)
        {
            case Beat.Hook:
                if(kael.LinkEnd>now)
                {
                    if(kael.Link!=trainer.Id)Fail("Die Kette muss Veyra treffen");
                    else Advance(Beat.Follow,kael.LinkEnd-now);
                }
                else if(kael.Timers[(int)Slot.E]>now && kael.Action.Ready &&
                    !battle.Shots.Any(s=>s.Owner==kael.Id))Fail("Die Kette ging vorbei");
                break;
            case Beat.Follow:
                if(began && swing is {Slot:Slot.E,Step:ActionStep.Follow})Advance(Beat.First);
                else if(kael.LinkEnd<=now)Fail("Das Fenster zum Nachziehen ist vorbei");
                break;
            case Beat.First:
                if(swing.Slot==Slot.Q && impact)
                {
                    if(!hit || swing.Step!=ActionStep.First){Fail("Den ersten Hieb auf Veyra richten");break;}
                    trainer.Target=kael.Id;trainer.NextThink=now+11;
                    Advance(Beat.Guard);
                }
                break;
            case Beat.Guard:
                if(trainer.Action is {Ready:false,Slot:Slot.Q})
                {
                    due=trainer.Action.Impact;
                    // No second thrust while the weaver casts.
                    trainer.Target=-1;
                }
                if(kael.Stats.Parries>0)Advance(Beat.Shoulder,kael.Window-now);
                else if(due!=0 && now>=due)Fail(kael.Timers[(int)Slot.W]>now?"Zu früh pariert":"Veyras Stoß verpasst");
                else if(now-Since>180)Fail("Für die Parade bei Veyra bleiben");
                break;
            case Beat.Shoulder:
                if(swing.Slot==Slot.D && impact)
                {
                    if(!hit)Fail("Den Schulterstoß auf Veyra richten");
                    else Advance(Beat.Second,kael.Window-now);
                }
                else if(kael.Window<=now)Fail("Schulterstoß direkt nach dem Konter");
                break;
            case Beat.Second:
                if(swing is {Slot:Slot.Q,Step:ActionStep.Second} && impact)
                {
                    if(hit)Advance(Beat.Catch,81);
                    else Fail("Nach dem Stoß umdrehen und Veyra treffen");
                }
                else if(kael.Window<=now)Fail("Die Schlagfolge ist abgelaufen");
                break;
            case Beat.Catch:
                bool caught=battle.Events.Any(f=>f.Actor==kael.Id && f.Spark==Spark.Break);
                if(caught && launched)Advance(Beat.Clear);
                else if(launched && !Flying || now-due>68)Fail("Klingenfang kurz vor dem Treffer");
                launched|=Flying;
                break;
        }
    }
}
