#nullable enable
using Catallaxy.World;
using System;
using System.Linq;
using System.Security.Cryptography;
using V=System.Numerics.Vector2;

internal static partial class Checks
{
    static void EdgeProbe(Reach shape)
    {
        var axis=Battle.Normal(shape.B-shape.A,V.UnitX);
        var normal=Battle.Side(axis);
        var field=new Field{A=shape.A,B=shape.B,Radius=shape.Radius};
        void Point(V at,V outward)
        {
            foreach(float sign in new[]{-1f,1f})
            {
                V q=at+outward*(shape.Radius+sign*.003f);
                Test(shape.Contains(q)==(sign<0) && field.Contains(q)==(sign<0) &&
                    Math.Sign(shape.Gap(q))==Math.Sign(sign),"lane edge at "+q);
            }
        }
        foreach(float t in new[]{0f,.25f,.5f,.75f,1})
        {
            V m=V.Lerp(shape.A,shape.B,t);
            Point(m,normal);Point(m,-normal);
        }
        for(int i=-3;i<=3;i++)
        {
            V d=Battle.Rotate(axis,i*.42f);
            Point(shape.A,-d);Point(shape.B,d);
        }
    }

    static void ArrowEdge(Loadout kit)
    {
        foreach(float margin in new[]{-.003f,.003f})
        {
            var sim=new Battle();
            var shooter=sim.Spawn(Kind.Liora,1,new V(-3,0),kit);
            var shot=sim.Description(shooter,Slot.R,ActionStep.First);
            var dummy=sim.Spawn(Kind.Iven,2,new V(1,shot.Width+margin));
            shooter.Input=new(default,new V(9,0),Slot.R);
            sim.Advance();
            var line=sim.ArrowPath(shooter);
            Test(line.Contains(dummy.At)==(margin<0),"arrow edge");
            EdgeProbe(line);
            for(int i=0;i<100;i++)sim.Advance();
            Test((dummy.Hp<dummy.MaxHp)==(margin<0),"arrow actually hit");
        }
    }

    internal static void GateCheck()
    {
        int initial=checks;
        using var store=new Archive(":memory:");
        var fight=new Breach(store);
        var w=fight.World;
        int overlap=0,guards=0,casts=0,heals=0,flights=0,contacts=0,landings=0;
        var crew=fight.Players;
        var hero=crew[0].Body;
        var target=crew[18].Body;
        Reach[] lines=[];
        using var state=IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        w.Sim.Trace+=(u,a)=>{
            if(a.Slot!=Slot.R)return;
            Test(a.Result==Outcome.Started,"R did not start");
            casts++;
            Console.WriteLine($"{fight.Frame} {u.Name} {a.Slot} {a.Result}");
        };
        Test(w.Match is {Launched:true,Needed:16} && crew.All(p=>!p.Bot && p.InBattle) &&
            crew.All(p=>p.Body.Build.Points==7),"32 active seats");
        while(fight.Frame<Breach.End)
        {
            fight.Next();
            state.AppendData(Wire.Public(w,w.Sim.Events));
            int tick=fight.Frame;
            if(fight.Charging().Length==8)
            {
                Test(tick is >=Breach.Overlap and <=231,"overlap window");
                overlap++;
            }
            if(tick==Breach.Overlap)
            {
                lines=crew.Skip(16).Take(2).Select(p=>Battle.Weave(p.Body)).ToArray();
                var arrow=w.Sim.ArrowPath(hero);
                foreach(var lane in lines.Append(arrow))EdgeProbe(lane);
                Test(arrow.Contains(target.At) && arrow.B.X<Citadel.Gate && arrow.B.X>target.At.X,
                    "arrow stops before closed gate");
                for(int i=0;i<=100;i++)
                {
                    var midpoint=V.Lerp(lines[0].A,lines[0].B,i*.01f)+V.UnitY*3.67f;
                    Test(arrow.Contains(midpoint) && lines.All(l=>l.Gap(midpoint)>1.54f),"walkable lane");
                }
            }
            if(tick>Breach.Overlap && tick<Breach.Strike)
                Test(lines[0]==Battle.Weave(crew[16].Body) && lines[1]==Battle.Weave(crew[17].Body),"stable telegraph");
            if(tick==Breach.Strike)
            {
                var walls=w.Sim.Fields.Where(f=>f.Kind==FieldKind.Wall && f.Owner==crew[1].Body.Id);
                Test(walls.Count()==5,"Orren raised five plates");
                foreach(var line in lines)
                    Test(w.Sim.Fields.Any(f=>f.Kind==FieldKind.Strand && f.A==line.A && f.B==line.B &&
                        f.Radius==line.Radius && f.Active(w.Time)),"telegraph matches actual field");
            }
            foreach(var e in w.Sim.Events)
            {
                if(e.Slot!=Slot.R)continue;
                var actor=w.Sim.At(e.Actor);
                Test(e.Tick==w.Time,"no delayed events");
                if(e.Spark==Spark.Guard && actor?.Kind==Kind.Orren && tick==Breach.Strike)guards++;
                if(e.Spark==Spark.Burst && actor?.Kind==Kind.Sera)heals++;
                if(e.Spark==Spark.Burst && actor?.Kind==Kind.Iven && tick==Breach.Strike)landings++;
                if(e.Spark==Spark.Cast && e.Actor==hero.Id && tick==257)flights++;
                if(e.Spark==Spark.Contact && e.Actor==hero.Id && e.Target==target.Id && tick==266)contacts++;
                if(e.Spark is Spark.Burst or Spark.Guard or Spark.Contact or Spark.Cast)
                    Console.WriteLine($"  {tick} {actor?.Name} {e.Spark} {w.Sim.At(e.Target)?.Name} {e.Slot} {e.Amount}");
            }
        }
        Test(casts==9 && overlap==8,"all eight classes charge before first impact");
        Test(guards==2 && landings==2 && heals==3,"shield and two rune strikes, three separate choir pulses");
        Test(flights==1 && contacts==1,"shot at 257, contact at 266");
        ArrowEdge(new(3,2,2,0,1));ArrowEdge(Loadout.Template(0));
        foreach(int build in new[]{0,1,2})
        {
            var u=new Battle().Spawn(Kind.Iven,1,V.Zero,Loadout.Template(build));
            u.Action.Origin=new(-2,1);u.Action.Goal=new(3,2);
            var weave=Battle.Weave(u);
            Test(weave.Radius==new[]{3.55f,1.62f,4.2f}[build] && (weave.A!=weave.B)==(build==1),"signature variant");
            EdgeProbe(weave);
        }
        Console.WriteLine($"BREACH_OK checks={checks-initial} ticks={fight.Frame} overlap={overlap} state={Convert.ToHexString(state.GetHashAndReset())}");
    }
}
