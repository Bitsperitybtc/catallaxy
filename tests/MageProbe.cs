#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Catallaxy.World;
using V=System.Numerics.Vector2;

// Two questions about Thessa: what happens in a duel, and can she hold a pack
// of beasts on her own? Bots play, so this finds broken numbers, not fun.
internal static class MageProbe
{
    sealed class Tally{public int Won,Ticks,Hurt;public readonly SortedDictionary<string,(int N,int Sum)> Rows=[];
        public void Add(string key,int amount=0){Rows.TryGetValue(key,out var r);Rows[key]=(r.N+1,r.Sum+amount);}}
    static void Note(Battle sim,Unit u,Tally t)
    {
        foreach(var e in sim.Events)
        {
            if(e.Actor==u.Id && e.Spark==Spark.Contact)t.Add("trifft "+e.Slot,e.Amount);
            else if(e.Target==u.Id && e.Spark==Spark.Contact)t.Add("leidet "+e.Slot,e.Amount);
            else if(e.Actor==u.Id && e.Spark==Spark.Burst)t.Add($"· Klang mit {e.Step}");
            else if(e.Actor==u.Id && e.Spark is Spark.Thaw or Spark.Pinned or Spark.Shiver or Spark.Gust or Spark.Roll or Spark.Freeze or Spark.Steam or Spark.Raise or Spark.Erupt)t.Add("· "+e.Spark);
        }
        if(u.Stunned>sim.Now || u.Rooted>sim.Now)t.Add("~ selbst fest");
        foreach(var v in sim.Actors)if(v.Alive && sim.Enemies(u,v))
        {
            if(v.Frozen>sim.Now)t.Add("~ friert");else if(v.Stunned>sim.Now)t.Add("~ betäubt");
            t.Add("~ Abstand",(int)(100*V.Distance(u.At,v.At)));
        }
    }
    static Tally Sum(Tally[] all)
    {
        var sum=new Tally();
        foreach(var t in all){sum.Won+=t.Won;sum.Ticks+=t.Ticks;sum.Hurt+=t.Hurt;
            foreach(var (k,v) in t.Rows){sum.Rows.TryGetValue(k,out var r);sum.Rows[k]=(r.N+v.N,r.Sum+v.Sum);}}
        return sum;
    }
    static void Print(string name,Tally t,int n,bool rows)
    {
        Console.WriteLine($"{name,-18} gewinnt {100*t.Won/n,3}%  Dauer {t.Ticks/60f/n:0.0} s  verliert {t.Hurt/n}% LP");
        if(rows)foreach(var (k,v) in t.Rows)Console.WriteLine(k[0]=='~'?$"    {k,-16} {v.N/60f/n:0.0} s{(v.Sum>0?$"  Mittel {v.Sum/100f/v.N:0.0} m":"")}":$"    {k,-16} {v.N/(float)n,5:0.0}×  {v.Sum/n}");
    }
    static Tally Duels(Kind other,int n)
    {
        var all=new Tally[n];
        Parallel.For(0,n,new ParallelOptions{MaxDegreeOfParallelism=12},i=>
        {
            var t=all[i]=new();
            var sim=new Battle(new Province{Arena=WarMode.Duel}){Adventure=true};
            Unit Add(Kind k,int side)
            {
                var u=sim.Spawn(k,side,War.StartAt(WarMode.Duel,side,0),Loadout.Template(i%3));
                u.Reset(u.At,0,true);u.Face=side==War.West?V.UnitX:-V.UnitX;u.Safe=76;return u;
            }
            bool swap=i%2==1;
            var a=Add(swap?other:Kind.Thessa,War.West);var b=Add(swap?Kind.Thessa:other,War.East);
            if(swap)(a,b)=(b,a);
            var left=new Rival(3000+i,Approach.Read);var right=new Rival(7000+i,i%4<2?Approach.Press:Approach.Read);
            while(sim.Now<TrialDuel.Limit && a.Alive && b.Alive)
            {
                TrialDuel.Apply(sim,a,left.Next(sim,a),0);TrialDuel.Apply(sim,b,right.Next(sim,b),0);
                sim.Advance();Note(sim,a,t);
            }
            t.Ticks=sim.Now;t.Won=a.Hp*(long)b.MaxHp>b.Hp*(long)a.MaxHp?1:0;t.Hurt=100-100*Math.Max(0,a.Hp)/a.MaxHp;
        });
        return Sum(all);
    }
    // Three beasts of the meadow run at one traveller on open ground.
    static Tally Pack(Kind hero,int n)
    {
        var all=new Tally[n];
        Parallel.For(0,n,new ParallelOptions{MaxDegreeOfParallelism=12},i=>
        {
            var t=all[i]=new();
            var sim=new Battle(new Ring(40,40)){Adventure=true};
            var u=sim.Spawn(hero,War.West,default,Loadout.Template(i%3));u.Reset(default,0,true);
            for(int k=0;k<3;k++)
            {
                var at=Battle.Rotate(V.UnitX,(k-1.5f)*.3f+i)*(8.5f+1.5f*k);
                var beast=sim.Spawn(k==1?Kind.Moth:Kind.Moss,2,at);
                var kind=Species.Get(beast.Kind);beast.MaxHp=beast.Hp=kind.Life;beast.Speed=kind.Speed;beast.Radius=kind.Radius;
                beast.Awake=true;beast.Target=u.Id;beast.Home=at;
            }
            while(sim.Now<60*60 && u.Alive && sim.Actors.Exists(v=>v.Side!=u.Side && v.Alive))
            {
                var prey=sim.Actors.Where(v=>v.Side!=u.Side && v.Alive).MinBy(v=>V.Distance(v.At,u.At))!;
                u.Input=Tactics.Fight(sim,u,prey,i%3);sim.Advance();Note(sim,u,t);
            }
            t.Ticks=sim.Now;t.Won=u.Alive && !sim.Actors.Exists(v=>v.Side!=u.Side && v.Alive)?1:0;t.Hurt=100-100*Math.Max(0,u.Hp)/u.MaxHp;
        });
        return Sum(all);
    }
    internal static void Run()
    {
        const int n=60;
        Print("Duell gegen Nyra",Duels(Kind.Nyra,n),n,true);
        Print("Duell gegen Kael",Duels(Kind.Kael,n),n,true);
        Print("Rudel Thessa",Pack(Kind.Thessa,n),n,true);
        foreach(var k in new[]{Kind.Iven,Kind.Liora,Kind.Sera,Kind.Nyra,Kind.Kael})Print("Rudel "+k,Pack(k,n),n,false);
    }
}
