#nullable enable
using System;
using System.Collections.Generic;

namespace Catallaxy.World;

// Local sparring uses the normal duel damage rules on the small practice lawn.
// Keep the player's inputs only. Recompute the opponent, including delayed
// perception and random choices, from the original seed on each take.
public sealed class PracticeDuel
{
    readonly Practice room;
    readonly Rival pilot;
    readonly List<(Order input,int pad,int hp)> history=[];
    public int CompareAt {get;private set;}
    int previousHealth;
    public int? Difference {get;private set;}
    public readonly Challenger Enemy;
    public const int Back=3*Battle.Hz;
    int pad;
    public bool Waiting {get;private set;}=true;
    public bool Over=>!room.Me.Alive || !room.Rival.Alive || room.Battle.Now>=TrialDuel.Limit;
    public int Result=>Math.Sign(room.Me.Hp*room.Rival.MaxHp-room.Rival.Hp*room.Me.MaxHp);
    public int Duration=>history.Count;
    public int Repeats {get;private set;}
    public int Branch {get;private set;}
    public Flash? Hardest {get;private set;}
    public Flash? Last {get;private set;}
    public Order Reply {get;private set;}

    internal PracticeDuel(Practice room,Challenger enemy)
    {
        this.room=room;Enemy=enemy;
        pilot=new(enemy.Seed,enemy.Style);
    }

    public void Start()=>Waiting=false;
    public void UsePad(int id)=>pad=id;
    public void Step(Order cmd)
    {
        var battle=room.Battle;
        if(Over || Waiting && !cmd.HasAction && pad==0){battle.Events.Clear();return;}
        Waiting=false;
        var me=room.Me;
        var foe=room.Rival;
        Reply=pilot.Next(battle,foe);
        TrialDuel.Apply(battle,me,cmd,pad);
        TrialDuel.Apply(battle,foe,Reply,pilot.Passage);
        battle.Advance();
        history.Add((cmd,pad,me.Hp));
        pad=0;
        if(battle.Now==CompareAt)Difference=me.Hp-previousHealth;
        foreach(var f in battle.Events)
            if(f.Target==me.Id && f.Spark==Spark.Contact && f.Amount>0)
            {
                Last=f;
                if(Hardest==null || f.Amount>Hardest.Value.Amount)Hardest=f;
            }
    }

    public Practice Rewind(int? tick=null)
    {
        int to=Math.Clamp(tick??Duration-Back,0,Math.Max(0,Duration-1));
        // Releasing a previously held draw on an unpressed physical key would
        // discard it. Return to the start of that hold instead.
        while(to>0 && history[to-1].input.Drawing)to--;
        var copy=new Practice(room.Me.Kind,room.Me.Build,Exercise.Bout,enemy:Enemy);
        var next=copy.Duel!;
        next.Start();
        for(int i=0;i<to;i++)
        {
            var step=history[i];
            next.pad=step.pad;
            copy.Step(step.input);
        }
        int compare=tick!=null && Hardest is {} strongest?strongest.Tick:
            Last is {} last && last.Tick>to?last.Tick:Duration;
        if(compare>to && compare<=Duration)
        {
            next.CompareAt=compare;
            next.previousHealth=history[compare-1].hp;
        }
        next.Branch=to;
        next.Repeats=Repeats+1;
        next.Waiting=true;
        copy.Battle.Events.Clear();
        return copy;
    }
}
