#nullable enable
using System;
using System.Linq;
using System.Threading.Tasks;
using Catallaxy.World;
using V=System.Numerics.Vector2;

// How much is there to learn? A beginner presses every ready key straight at
// the opponent. The practised hand plays the same Nyra with NightPath: walls,
// recalls, the shadow, the parry and the execution mark. Both see and react equally late.
internal static class SkillGap
{
    static Order Beginner(Battle sim,Unit u,Unit foe,Random dice,ref int next)
    {
        var axis=foe.At-u.At;float range=axis.Length();
        if(sim.Now<next)return new(range>2?axis:default,foe.At,Attack:range<2.4f,Selected:foe.Id,Number:sim.Now+1);
        next=sim.Now+dice.Next(12,27);
        foreach(var slot in Enumerable.Range(1,Loadout.Keys).Select(i=>(Slot)i).OrderBy(_=>dice.Next()))
            if(u.Timers[(int)slot]<=sim.Now && range<(slot==Slot.Q?8:4.5f))
                return new(default,foe.At,slot,Selected:foe.Id,Number:sim.Now+1);
        return new(axis,foe.At,Attack:range<2.4f,Selected:foe.Id,Number:sim.Now+1);
    }
    // Share of duels won by Nyra against the class, played by either hand.
    static int Wins(bool practised,Kind other,bool otherPractised,int n)
    {
        int won=0;
        Parallel.For(0,n,new ParallelOptions{MaxDegreeOfParallelism=8},i=>
        {
            var sim=new Battle(new Province{Arena=WarMode.Duel}){Adventure=true};
            Unit Add(Kind k,int side)
            {
                var u=sim.Spawn(k,side,War.StartAt(WarMode.Duel,side,0),Loadout.Template(i%3));
                u.Reset(u.At,0,true);u.Face=side==War.West?V.UnitX:-V.UnitX;u.Safe=76;return u;
            }
            bool swap=i%2==1;
            var a=Add(swap?other:Kind.Nyra,War.West);var b=Add(swap?Kind.Nyra:other,War.East);
            if(swap)(a,b)=(b,a);
            var dice=new Random(900+i);int na=0,nb=0;
            var left=new Rival(3000+i,i%4<2?Approach.Press:Approach.Read);var right=new Rival(7000+i,Approach.Press);
            while(sim.Now<TrialDuel.Limit && a.Alive && b.Alive)
            {
                TrialDuel.Apply(sim,a,practised?left.Next(sim,a):Beginner(sim,a,b,dice,ref na),0);
                TrialDuel.Apply(sim,b,otherPractised?right.Next(sim,b):Beginner(sim,b,a,dice,ref nb),0);
                sim.Advance();
            }
            if(a.Hp*(long)b.MaxHp>b.Hp*(long)a.MaxHp)System.Threading.Interlocked.Increment(ref won);
        });
        return won;
    }
    internal static void Run()
    {
        const int n=120;
        Console.WriteLine($"SKILL mirror practised={100*Wins(true,Kind.Nyra,false,n)/n}%");
        foreach(var k in Enumerable.Range(0,Catalog.Available).Select(i=>(Kind)i).Where(k=>k!=Kind.Nyra))
            Console.WriteLine($"SKILL {k,-7} beginner={100*Wins(false,k,true,n)/n}% practised={100*Wins(true,k,true,n)/n}%");
    }
}
