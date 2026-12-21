#nullable enable
using System;
using V=System.Numerics.Vector2;

namespace Catallaxy.World;

// The exercises only set up the opponent and read actual combat outcomes.
// The client uses its own bindings to explain the next action.
public abstract class CombatLesson
{
    protected readonly Battle sim;
    protected readonly Unit hero,rival;
    public readonly int Index;
    public const int Count=4;
    public abstract string Title {get;}
    public abstract string Aim(Keymap keys);
    public virtual string Help(Keymap keys)=>"";
    public virtual (V a,V b)? Guide=>null;
    public bool Done {get; private set;}
    public bool Passed {get; private set;}
    public string Message {get; private set;}="";
    public int Deadline {get;protected set;}
    public int Begin {get;protected set;}
    public int Stage {get;protected set;}
    public bool Last=>Index==Count-1;
    public int Next=>Passed?Index+1:Index;

    protected CombatLesson(Practice room,int index)
    {
        if(index<0 || index>=Count)throw new ArgumentOutOfRangeException(nameof(index));
        Index=index;sim=room.Battle;hero=room.Me;rival=room.Rival;
    }
    public static bool Supports(Kind kind)=>kind is Kind.Liora or Kind.Kael or Kind.Iven or Kind.Sera;
    public static Loadout Build(Kind kind)=>kind switch
    {
        Kind.Kael or Kind.Iven=>Loadout.Template(0),
        Kind.Liora=>new(2,2,3,0,3),
        Kind.Sera=>new(4,2,1,2,3),
        _=>throw new ArgumentException("Keine Meisterprobe für "+kind)
    };
    public static Kind Foe(Kind kind)=>kind is Kind.Kael or Kind.Iven or Kind.Sera?Kind.Liora:Kind.Iven;
    internal static CombatLesson For(Practice room,int index)=>room.Me.Kind switch
    {
        Kind.Kael=>new SwordLesson(room,index),
        Kind.Iven=>new LoomLesson(room,index),
        Kind.Sera=>new CantataLesson(room,index),
        Kind.Liora=>new WindLesson(room,index),
        _=>throw new ArgumentException("Keine Meisterprobe für "+room.Me.Kind)
    };

    protected void Step(int stage,int deadline=0)
    {
        Begin=sim.Now;Deadline=deadline;
        Stage=stage;
    }
    protected void Finish(bool pass,string message)
    {
        Done=true;Passed=pass;Message=message;
        Deadline=0;
    }
    protected bool IsLate=>Deadline!=0 && sim.Now>=Deadline;
    public virtual void Prepare(){}
    public abstract void Observe();
}
