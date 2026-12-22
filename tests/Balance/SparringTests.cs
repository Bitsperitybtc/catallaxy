#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Catallaxy.World;
using V=System.Numerics.Vector2;

internal static partial class Checks
{
    static (V,V,float,float,int,int,int,int,int,int,Order) Mirror(Practice p)=>
        (p.Me.At,p.Rival.At,p.Me.Gauge,p.Rival.Gauge,p.Me.Hp,p.Rival.Hp,p.Battle.Now,
            p.Battle.Fields.Count,p.Battle.Shots.Count,p.Battle.Actors.Count,p.Duel!.Reply);
    internal static void SparringTests()
    {
        int initial=checks,cases=0,forks=0,endings=0,steps=0;
        var started=System.Diagnostics.Stopwatch.StartNew();
        for(int i=0;i<Catalog.Available;i++)
        for(int j=0;j<Catalog.Available;j++)
        {
            var enemy=new Challenger((Kind)j,Loadout.Template((i+j)%3),(Approach)(i%2),2729+41*j);
            var practice=new Practice((Kind)i,Loadout.Template(j%3),Exercise.Bout,enemy:enemy);
            var duel=practice.Duel!;
            for(int t=0;t<45;t++)practice.Step(new(default,practice.Rival.At));
            Test(duel.Waiting && practice.Battle.Now==0 && practice.Me.Hp==practice.Me.MaxHp,"mouse movement preserves ready state");
            var bot=new Rival(7123+i,(Approach)(j%2));
            var orders=new List<(Order cmd,int pad)>();
            var frames=new List<(V,V,float,float,int,int,int,int,int,int,Order)>();
            duel.Start();
            while(!duel.Over && duel.Duration<1730)
            {
                var cmd=bot.Next(practice.Battle,practice.Me);
                orders.Add((cmd,bot.Passage));
                duel.UsePad(bot.Passage);
                practice.Step(cmd);
                frames.Add(Mirror(practice));
            }
            if(duel.Over)
            {
                var end=Mirror(practice);
                for(int t=0;t<120;t++)practice.Step(new(V.UnitX,default,Slot.Q));
                Test(end==Mirror(practice),"round result held, no respawn");
                endings++;
            }
            Test(!duel.Waiting && practice.Battle.Now==orders.Count && duel.Duration==orders.Count,"one order per step");
            foreach(int target in new[]{Math.Max(0,orders.Count-PracticeDuel.Back),orders.Count/2})
            {
                var copy=duel.Rewind(target);
                var take=copy.Duel!;
                Test(take.Waiting && take.Duration<=target && take.Duration==copy.Battle.Now && take.Duration==take.Branch &&
                    take.Repeats==1 && take.Enemy==enemy && !take.Over && !copy.Battle.Events.Any(),"branch is controllable");
                Test(take.Duration==0 || !orders[take.Duration-1].cmd.Drawing && Mirror(copy)==frames[take.Duration-1],"rewind to complete action");
                int step=copy.Battle.Now;
                for(int t=0;t<28;t++)copy.Step(default);
                Test(step==copy.Battle.Now,"pause is a real pause");
                take.Start();
                for(int t=step;t<orders.Count;t++)
                {
                    take.UsePad(orders[t].pad);
                    copy.Step(orders[t].cmd);
                    Test(Mirror(copy)==frames[t],"reconstruct memory, input and motion exactly");
                    steps++;
                }
                Test(take.Last==duel.Last && take.Hardest==duel.Hardest,"no duplicate hits");
                Test(take.Difference is null or 0,"identical HP at identical time");
                forks++;
            }
            var replay=duel.Rewind(0);
            replay.Step(new(-V.UnitX,V.One,Slot.Dodge));
            Test(replay.Duel!.Duration==1 && replay.Me.Action.Slot==Slot.Dodge && practice.Battle.Now==orders.Count,
                "alternative first step leaves original untouched");
            cases++;
        }
        Test(endings>0,"at least one full duel");
        Console.WriteLine($"SPARRING_OK pairs={cases} endings={endings} rewinds={forks} steps={steps} checks={checks-initial} elapsed={started.ElapsedMilliseconds}ms");
    }
}
