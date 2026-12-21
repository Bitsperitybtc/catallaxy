#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Catallaxy.World;
using V=System.Numerics.Vector2;

internal static partial class Checks
{
    sealed class Divider:IGround
    {
        public V Path(Unit u,V from,V to)=>to;
        public bool Visible(V from,V to)=>(from.X<1)==(to.X<1);
        public bool Hook(V at,out V anchor){anchor=default;return false;}
    }
    internal static void Impacts()
    {
        int initial=checks;
        foreach(int shield in new[]{0,1,18,42,43,44,150})
        {
            var b=new Battle();
            var u=b.Spawn(Kind.Liora,1,default);
            var v=b.Spawn(Kind.Kael,2,new(2,0));
            if(shield!=0)b.Protect(v,v,shield,90);
            int raw=u.Kit!.Attack;
            Test(b.Hit(u,v,raw)==(raw>shield),"unshielded hit result");
            Test(v.Hp==v.MaxHp-Math.Max(0,raw-shield) && v.Shield==Math.Max(0,shield-raw),"shield accounting");
            int Sum(Spark spark)=>b.Events.Where(e=>e.Actor==u.Id && e.Target==v.Id && e.Spark==spark).Sum(e=>e.Amount);
            Test(Sum(Spark.Absorbed)+Sum(Spark.Contact)==raw,"two honest components");
            Test(Sum(Spark.Contact)==v.MaxHp-v.Hp,"spoken damage matches hp");
            Test(Sum(Spark.Absorbed)==v.Stats.Absorbed,"reported guard matches mitigation");
        }
        foreach(int start in new[]{0,22,41,47,51,58,77})
        foreach(int span in new[]{30,85,96,116})
        {
            var b=new Battle();
            var u=b.Spawn(Kind.Sera,1,default);
            var v=b.Spawn(Kind.Kael,1,new(2,0));
            b.Protect(u,v,start,span);b.Protect(u,v,47,85);
            var shields=b.Events.Where(f=>f.Spark==Spark.Shield && f.Target==v.Id).ToArray();
            Test(v.Shield==Math.Max(47,start) && shields.Sum(f=>f.Amount)==v.Shield,"shield does not add twice");
            Test(v.ShieldEnd==(start==0?85:Math.Max(span,85)),"only the longer shield counts");
            Test(shields.Count(f=>f.Amount==0)==(start>=47 && span<85?1:0),"only a renewal reports zero");
            Test(shields.Length==(start==0 || start>=47 && span>=85?1:2),"no feedback when unchanged");
        }
        foreach(string variant in new[]{"normal","parry","wall","dodge","beside","miss","late"})
        {
            var b=new Battle(variant=="wall"?new Divider():null);
            var u=b.Spawn(Kind.Liora,1,default);
            var v=b.Spawn(Kind.Kael,2,new(2,variant=="beside"?3:0));
            var cues=new List<Flash>();
            for(int i=1;i<=38;i++)
            {
                if(i==1)u.Input=new(default,variant=="miss"?-V.UnitX:V.UnitX,Attack:true,Number:i);
                if(i==13 && variant=="parry")v.Input=new(default,u.At,Slot.W,Number:i);
                if(i==13 && variant is "dodge" or "beside" || i==14 && variant=="late")
                    v.Input=new(V.UnitY,v.At+V.UnitY,Slot.Dodge,Number:i);
                b.Advance();cues.AddRange(b.Events);
            }
            int Count(Spark spark)=>cues.Count(e=>e.Spark==spark && (e.Actor==u.Id || e.Target==u.Id));
            Test(Count(Spark.Slipped)==(variant=="dodge"?1:0),"true dodge once "+variant);
            Test(Count(Spark.Guard)==(variant=="parry"?1:0),"parry once "+variant);
            Test(Count(Spark.Obstructed)==(variant=="wall"?1:0),"cover once "+variant);
            Test(Count(Spark.Miss)==(variant is "beside" or "miss"?1:0),"visible miss once "+variant);
            Test(v.MaxHp-v.Hp==(variant is "normal" or "late"?43:0),"real loss "+variant);
        }
        Console.WriteLine($"IMPACT_OK checks={checks-initial} outcomes=7 shields=7 renewals=28");
    }
}
