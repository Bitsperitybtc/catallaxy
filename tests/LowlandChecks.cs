using System;
using System.Linq;
using System.Collections.Generic;
using Catallaxy.World;
using V=System.Numerics.Vector2;

internal static partial class Checks
{
    static bool Dry(V p,float size)
    {
        if(!Province.Open(p) || Province.Refuge(p))return false;
        for(int i=0;i<8;i++)if(!Province.Open(p+Battle.Rotate(V.UnitX,i*MathF.PI/4)*size))return false;
        return true;
    }
    static bool ClearDen(Den d,V site)
    {
        for(int i=-5;i<=5;i++)
            if(!Dry(site+d.Roam*(i*.2f),Species.Get(d.Animal).Radius*.93f))return false;
        return true;
    }
    public static void Lowland()
    {
        int n=0;
        foreach(var d in Bellvale.Dens)
        {
            if(ClearDen(d,d.At))continue;
            n++;
            var closest=Enumerable.Range(-18,37).SelectMany(x=>Enumerable.Range(-18,37).Select(y=>new V(x*.311f,y*.311f)+d.At))
                .OrderBy(v=>V.DistanceSquared(v,d.At)).FirstOrDefault(v=>ClearDen(d,v));
            Console.WriteLine($"NEST {d.Animal} {d.At} blocked => {closest}");
        }
        Test(n==0,"dry nests "+n);
        using var shared=new Archive(":memory:");
        var realm=new Realm(shared);
        realm.SeedProvince();
        Test(Bellvale.Dens.All(d=>realm.Fauna.Any(u=>u.Home==d.At && u.Kind==d.Animal && u.Passive==d.Grazing)),"all species in the real province");
        for(int i=0;i<785;i++)realm.Step();
        foreach(var beast in realm.Fauna.Where(v=>ValeHunts.Local(v.Kind)))
        {
            Test(Province.Open(beast.At) && !beast.InCombat(785) && Realm.Trackable(beast.Kind),"undisturbed "+beast.Kind);
            if(beast.Patrol!=V.Zero)
                Test(V.DistanceSquared(beast.At,Battle.PatrolSpot(beast,785))<.021f,"open patrol "+beast.At);
        }

        foreach(var k in Species.All.Keys.Where(ValeHunts.Local))
        foreach(bool evade in new[]{false,true})
        {
            using var o=new Observation(k);
            Test(Province.Open(o.Me.At) && realm.Fauna.Any(v=>v.Kind==k && v.Home==o.Subject.Home),"real lair "+k);
            ActionState lockOn=default;
            bool seam=false;
            int pulses=0;
            for(int i=1;i<=o.Limit;i++)
            {
                o.Next(evade,evade);
                var a=o.Subject.Action;
                if(i==63)Test(o.Subject.Target<0 && o.Rider.Data.Bestiary.GetValueOrDefault(k)?.Seen==1,"observe "+k);
                if(a.Start==i)
                {
                    if(o.Warned==i)lockOn=a;
                    if(i<=o.Impact)pulses++;
                    if(ValeHunts.Echo(o.Subject) && i==o.Impact)
                        Test(V.DistanceSquared(a.Goal,lockOn.Goal)>(evade?1:-1) && a.Impact==i+ValeHunts.Recoil,"second ring locks once");
                }
                if(o.Warned>0 && i<o.Impact)
                    Test(a.Goal==lockOn.Goal && a.To==lockOn.To && a.Charge==lockOn.Charge,"static tell "+k);
                if(i==o.Impact && k==Kind.Crab && evade)
                    seam=ValeHunts.Seam(o.Subject,o.Me.At) && !ValeHunts.Contains(k,a,o.Me.At);
                if(!evade && o.Impact>0 && i>=o.Impact+ValeHunts.After(o.Subject)+1)break;
            }
            Console.WriteLine($"HUNT {k} run={evade} t={o.Now} start={o.Warned} impact={o.Impact} loss={o.FirstLoss} hp={o.Me.Hp} foe={o.Subject.Hp} pos={o.Me.At} kills={o.Rider.Data.Bestiary.GetValueOrDefault(k)?.Kills}");
            Test(o.Impact-o.Warned==Species.Get(k).Windup && pulses==(k==Kind.Heron?2:1),"complete pattern "+k);
            if(k==Kind.Boar)Test(lockOn.Charge!=0 && V.DistanceSquared(ValeHunts.Bend(lockOn,.34f),V.Lerp(lockOn.Origin,lockOn.Goal,.5f))>1,"real bend");
            if(evade)
            {
                Test(o.FirstLoss==0 && !o.Subject.Alive && o.Rider.Data.Bestiary[k].Kills==1,"return "+k);
                Test(o.Rider.Data.Bestiary[k].Counters>=1,"credit "+k);
                if(k==Kind.Crab)Test(seam,"inside open claws");
            }
            else
            {
                bool contact=k==Kind.Boar?o.FirstLoss>o.Impact-ValeHunts.Stride && o.FirstLoss<o.Impact:o.FirstLoss==o.Impact;
                Test(contact && o.Me.MaxHp-o.Me.Hp==pulses*Species.Get(k).Hit,"standing still "+k);
                Test(o.Rider.Data.Bestiary[k].Counters==0,"false counter "+k);
            }
        }
        Console.WriteLine($"LOWLAND_OK nests={Bellvale.Dens.Count} fauna={realm.Fauna.Count} species={Species.All.Count}");
    }
}
