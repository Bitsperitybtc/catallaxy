#nullable enable
using System;
using System.Collections.Generic;
using V=System.Numerics.Vector2;

namespace Catallaxy.World;
public enum Exercise : byte { Free,Guard,Hunt,Chain,Master,Bout }
public readonly record struct Reaction(int Signal,int Impact,int Input,bool Success)
{
    public float? Milliseconds=>Input<Signal?null:(Input-Signal)*1000f/Battle.Hz;
}

// Matches are isolated from the adventure profile. Practice can seed resources,
// but attacks, movement, geometry, cooldowns and revives use the combat rules.
public sealed class Practice
{
    readonly Random delays;
    int signal,impact,input=-1,previous,guardSpan;
    internal readonly List<int> Windows=[];
    public Battle Battle {get;}
    public Unit Me {get;}
    public Unit Rival {get;}
    public readonly List<Reaction> Results=[];
    public readonly List<int> SelectionTicks=[];
    public bool SelectPrompt=>Mode==Exercise.Guard && Results.Count is 1 or 3 or 6 or 8 &&
        signal==0 && Rival.NextThink-Battle.Now is >0 and <114;
    public readonly Exercise Mode;
    public ChainLesson? Chain {get;}
    public CombatLesson? Course {get;}
    public PracticeDuel? Duel {get;}
    public readonly List<Attempt> Commands=[];
    public Practice(Kind kind,Loadout build,Exercise mode=Exercise.Free,int seed=83,int lesson=0,Challenger? enemy=null)
    {
        Mode=mode;
        delays=new Random(seed);
        Battle=new(new Ring{Ruins=mode is Exercise.Free or Exercise.Bout?Ring.Yard:[],Ponds=mode is Exercise.Free or Exercise.Bout?Ring.YardPonds:[]}){Training=true,WaitForHandler=mode==Exercise.Free};
        Battle.Trace=(u,c)=>{if(u.Id==0)Commands.Add(c);};
        if(mode==Exercise.Bout)
        {
            var foe=enemy??new Challenger(kind==Kind.Kael?Kind.Liora:Kind.Kael,Loadout.Template(0),Approach.Read,seed);
            if(!Catalog.Playable(foe.Kind))throw new ArgumentException("Duellpartner");
            Me=Battle.Spawn(kind,War.West,new(-5.41f,0),build);
            Rival=Battle.Spawn(foe.Kind,War.East,new(5.41f,0),foe.Build);
            Me.Reset(Me.At,0,true);Rival.Reset(Rival.At,0,true);
            Me.Face=V.UnitX;Rival.Face=-V.UnitX;
            Duel=new PracticeDuel(this,foe);
            return;
        }
        if(mode==Exercise.Master)
        {
            Me=Battle.Spawn(kind,1,new(-2.8f,0),CombatLesson.Build(kind));
            Rival=Battle.Spawn(CombatLesson.Foe(kind),2,new(2.8f,0),new(0,0,0,0,1));
            Rival.Face=-V.UnitX;
            Course=CombatLesson.For(this,lesson);
            return;
        }
        Me=Battle.Spawn(kind,1,new(-2.8f,0),build);
        Rival=Battle.Spawn(Kind.Trainer,2,new(2.8f,0));
        Rival.Name="Veyra";Rival.Face=-V.UnitX;
        if(mode==Exercise.Chain)Chain=new(this);
        else if(mode==Exercise.Guard)
        {
            Rival.Target=Me.Id;
            Rival.Hp=Rival.MaxHp=10000;
            Rival.NextThink=delays.Next(48,117);
        }
        else
        {
            Battle.Spawn(Kind.Trainer,2,new(4.3f,-3.3f)).Name="Lanze";
            var mate=Battle.Spawn(kind==Kind.Kael?Kind.Iven:Kind.Kael,1,new(-5.3f,3.8f));
            mate.Partner=true;
            if(kind==Kind.Sera)
            {
                Me.Hp=450;mate.At=new(1,2.62f);mate.Hp=255;
            }
            if(kind==Kind.Kael)Me.Gauge=100;
        }
    }

    public void Step(Order cmd)
    {
        if(Duel!=null){Duel.Step(cmd);return;}
        int now=Battle.Now;
        if(Mode==Exercise.Hunt)
        {
            Rival.Target=Me.Id;
            if(Rival.Free(now) && Rival.Rooted<=now && now<Rival.NextThink)
            {
                float side=MathF.Sin(now*.031f);
                Rival.At=Battle.Ground.Path(Rival,Rival.At,Rival.At+new V(0,side*.074f));
            }
        }
        if(Mode==Exercise.Guard && Results.Count==10)Rival.Target=-1;
        if(Mode==Exercise.Free)
            foreach(var u in Battle.Actors)if(!u.Player && !u.Pet)u.Target=-1;
        Me.Input=Course?.Done==true?default:cmd;
        if(Course is {Done:false})Course.Prepare();
        Chain?.Before();
        Battle.Advance();
        Chain?.After();
        if(Course is {Done:false})Course.Observe();
        if(Mode==Exercise.Guard)
        {
            if(Rival.Action.Slot!=Slot.None && Rival.Action.Start==Battle.Now)
            {
                signal=Battle.Now;impact=Rival.Action.Impact;input=-1;previous=Me.Stats.Parries;guardSpan=0;
                Rival.NextThink=Battle.Now+delays.Next(195,275);
            }
            if(signal!=0 && Me.LastAttempt is {Slot:Slot.W,Result:Outcome.Started} a && a.Started==Battle.Now && input<0)
            {
                input=Battle.Now;
                guardSpan=Catallaxy.World.Battle.ParryDuration(Me,input);
            }
            if(signal!=0 && Battle.Now>=impact)
            {
                Windows.Add(impact-(guardSpan>0?guardSpan:Catallaxy.World.Battle.ParryDuration(Me,impact))+1);
                Results.Add(new(signal,impact,input,Me.Stats.Parries>previous));
                signal=0;
            }
        }
        foreach(var u in Battle.Actors)
            if(!u.Pet && u.Hp<=0 && Battle.Now-u.LostAt>=112)
            {
                u.Reset(u.Home,Battle.Now,false);
                Battle.Emit(Spark.Rise,u,u.At);
            }
    }

    public Order Demonstrate()
    {
        int frame=Battle.Now+1;
        var goal=Rival.At;
        if(Me.Kind==Kind.Fenna)
        {
            var key=frame switch {14=>Slot.Q,47=>Slot.W,124=>Slot.Q,149=>Slot.D,185=>Slot.R,253=>Slot.F,287=>Slot.E,_=>Slot.None};
            return new(default,frame==149?new(3.84f,1.82f):goal,key,Number:frame,Selected:Rival.Id);
        }
        if(Me.Kind==Kind.Tamo)
        {
            var key=frame switch {15=>Slot.W,51=>Slot.Q,82=>Slot.D,129=>Slot.F,179=>Slot.R,264=>Slot.Q,_=>Slot.None};
            return new(default,frame==15?new(-.47f,.4f):goal,key,Number:frame,Selected:Rival.Id);
        }
        if(Me.Kind==Kind.Orren)
        {
            var key=frame switch {18=>Slot.W,64=>Slot.E,102=>Slot.Q,151=>Slot.R,225=>Slot.F,279=>Slot.Q,_=>Slot.None};
            V advance=new(.383f,.924f);
            V move=frame is >197 and <243?advance:default;
            return new(move,frame is >=151 and <=246?Me.At+advance*3:goal,key,Number:frame);
        }
        if(Me.Kind==Kind.Nyra)
        {
            var key=frame switch {12=>Slot.F,26=>Slot.Q,48=>Slot.Q,74=>Slot.Q,104=>Slot.W,126=>Slot.Q,146=>Slot.W,172=>Slot.E,196=>Slot.D,236=>Slot.R,300=>Slot.A,_=>Slot.None};
            return new(default,frame==104?Rival.At+Battle.Normal(Rival.At-Me.At,Me.Face)*1.7f:goal,key,Number:frame,Selected:Rival.Id);
        }
        if(Me.Kind==Kind.Thessa)
        {
            var key=frame switch {14=>Slot.W,48=>Slot.S,84=>Slot.A,116=>Slot.Q,140=>Slot.E,176=>Slot.D,212=>Slot.R,310=>Slot.F,_=>Slot.None};
            return new(default,frame is 84 or 140?V.Lerp(Me.At,goal,.6f):goal,key,Number:frame,Selected:Rival.Id);
        }
        if(Me.Kind==Kind.Liora)
        {
            var key=frame switch {
                13=>Slot.W,86=>Slot.Q,124=>Slot.E,177=>Slot.R,272=>Slot.Q,_=>Slot.None
            };
            return new(default,frame==124?new V(-3,2.1f):goal,key,Number:frame,Held:frame is >42 and <86?Slot.Q:Slot.None);
        }
        if(Me.Kind==Kind.Sera)
        {
            var key=frame switch {9=>Slot.Q,45=>Slot.W,84=>Slot.E,142=>Slot.R,_=>Slot.None};
            return new(default,frame==45?Me.At:frame==84?new V(1.48f,0):goal,key,Number:frame);
        }
        if(Me.Kind==Kind.Iven)
        {
            var key=frame switch {
                19 or 73=>Slot.W,104=>Slot.D,116=>Slot.Q,151=>Slot.E,204=>Slot.R,_=>Slot.None
            };
            V aim=frame switch {19=>new(.15f,.0f),73=>new(5.2f,.0f),_=>goal};
            return new(default,aim,key,Number:frame);
        }
        if(Me.Kind==Kind.Kael)
        {
            var key=frame switch {
                12=>Slot.E,41=>Slot.E,64=>Slot.Q,89=>Slot.Q,116=>Slot.Q,159=>Slot.R,191=>Slot.Q,
                216=>Slot.Q,241=>Slot.Q,267=>Slot.Q,_=>Slot.None
            };
            return new(default,goal,key,Number:frame);
        }
        return default;
    }
}
