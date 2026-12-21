#nullable enable
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Catallaxy.World;
using V=System.Numerics.Vector2;

internal static partial class Checks
{
    internal static void LakeChart(string dest)
    {
        static float[] Local(V v)=>[v.X,v.Y-Lake.Level];
        File.WriteAllBytes(dest,Wire.Encode(new{
            Land=Lake.Platforms.Select(p=>new{a=Local(p.A),b=Local(p.B),r=p.Start,s=p.End,w=(int)p.Way,c=p.Room.ToString()}),
            Piers=Lake.Piers.Select(p=>new{p=Local(p.At),r=p.Radius}),
            Icons=new[]{Lake.Exit,Lake.Chime,Lake.Nest,Lake.West,Lake.East,Lake.Watch,Lake.Rope,Lake.Spill}.Select(Local)
        }));
    }
    internal static void LakeFloor()
    {
        int begin=checks,samples=0,trips=0;
        var map=new Province();var path=new ClickRoute();
        var hero=new Unit(0,Kind.Kael,1,Lake.Landing,default);
        string Where(V point)=>Lake.Plan(point).ToString();
        float Travel(V start,V end)
        {
            hero.At=hero.Prev=start;
            if(!path.Plan(map,hero,end) || path.Adjusted)
                throw new InvalidOperationException($"unreachable {Where(start)} => {Where(end)} [{map.LakePaths}] result {Where(path.End)}");
            float length=0;
            for(int step=0;step<720;step++)
            {
                V q=path.Turn(map,hero);
                V last=hero.At;
                V next=Battle.Limit(last,q,.107f);
                hero.At=map.Path(hero,last,next);
                if(!map.CanStand(hero.At) || V.Distance(hero.At,next)>.24f)
                    throw new InvalidOperationException("walking through walls "+Where(last));
                length+=V.Distance(last,hero.At);
                if(V.Distance(hero.At,end)<.11f){trips++;return length;}
            }
            throw new InvalidOperationException($"stuck {Where(hero.At)} between {Where(start)} and {Where(end)}");
        }
        float Walk(params V[] steps)
        {
            float length=0;
            for(int i=1;i<steps.Length;i++)
            {
                length+=Travel(steps[i-1],steps[i]);
                Travel(steps[i],steps[i-1]);
            }
            return length;
        }
        Test(Lake.Surface(Bellvale.Mouth) && Lake.Below(Lake.Landing) && !map.Visible(Bellvale.Mouth,Lake.Landing),"independent pages");
        Test(!new Footpath().Plan(Lake.Pool,Lake.Landing) && !new Footpath().Plan(Bellvale.Mouth,Lake.Exit),"no cross-page walking");
        Test(Province.Open(Lake.MillBank),"home bank");
        Test(!map.CanStand(Lake.At(0,32)) && !map.CanStand(Lake.At(0,-6)) && !map.CanStand(Lake.Pool),"before first strike");
        float full=Walk(Lake.Track);
        float retreat=Walk(Lake.Exit,Lake.Landing);
        float hidden=Walk(Lake.Chime,Lake.At(-21.92f,50.22f),Lake.Fall,Lake.Nest);
        float dry=Walk(Lake.Chime,Lake.At(12,46),Lake.Iris,Lake.At(19,24),Lake.Crossing);
        map.LakePaths=LakeWay.Steps;
        float quick=Walk(Lake.Chime,Lake.Crossing);
        Test(dry>quick*1.35f && !map.CanStand(Lake.Pool) && !map.CanStand(Lake.At(0,-6)),"a genuine shortcut");
        map.LakePaths=LakeWay.Gallery;
        float straight=Walk(Lake.Crossing,Lake.At(0,-6),Lake.Junction,Lake.Sill,Lake.Seat,Lake.Rope,Lake.Pool);
        Test(!map.CanStand(Lake.Spill) && !map.CanStand(Lake.At(0,32)),"gate before overflow");
        map.LakePaths=LakeWay.All;
        float back=Walk(Lake.Pool,Lake.Spill);
        foreach(var p in Lake.Piers)
            Test(!map.CanStand(p.At) && !map.Visible(p.At-V.UnitX*1.75f,p.At+V.UnitX*1.75f),"pier "+Where(p.At));
        foreach(V point in new[]{Lake.West,Lake.East,Lake.Pool})
        {
            for(int i=0;i<32;i++)
            {
                float extent=point==Lake.Pool?15.7f:12.3f;
                V d=Battle.Rotate(V.UnitY,MathF.Tau*i/32);
                Test(map.CanStand(point+d*extent) && map.Visible(point,point+d*extent),"clear for attacks "+Where(point));
            }
        }
        var chart=Chart.LakeMap;
        foreach(var opt in new[]{LakeWay.Dry,LakeWay.Steps,LakeWay.Gallery,LakeWay.All})
        {
            map.LakePaths=opt;
            for(float x=-50;x<=50;x+=.65f)
            for(float z=-99;z<=88;z+=.65f)
            {
                var point=Lake.At(x,z);
                if(!map.CanStand(point) || Lake.Clearance(point,opt)<.002f)continue;
                samples++;
                if(!Province.Open(point) || !chart.Valid(chart.Plot(point),point,map) ||
                    V.Distance(point,chart.Read(chart.Plot(point)))>.001f)
                    throw new InvalidOperationException("paper "+Where(point));
            }
        }
        Console.WriteLine($"LAKE_FLOOR_OK shelves={Lake.Platforms.Length} piers={Lake.Piers.Length} routes={trips} checks={checks-begin} samples={samples} dry={dry:F1} steps={quick:F1} cove={hidden:F1} circuit={full:F1} exit={retreat:F1} heart={straight:F1} back={back:F1}");
    }
}
