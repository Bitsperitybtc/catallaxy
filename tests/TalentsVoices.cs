#nullable enable
using System.Linq;
using Catallaxy.World;
using V=System.Numerics.Vector2;

internal static partial class Checks
{
    static bool BowNode(Loadout sheet,int node)
    {
        var t=new Trial(Kind.Liora,sheet,node==6?5.87f:node is 4 or 7?5:node==10?3.7f:4);
        var u=t.Hero;var v=t.Victim;
        if(node<=3)
        {
            var rear=t.Sim.Spawn(Kind.Iven,2,new(6,0));
            DrawTicks(t,42);t.Press(Slot.Q);t.Wait(25);
            if(node==0)return v.Slow>t.Sim.Now;
            if(node==1)return v.MarkEnd>t.Sim.Now;
            if(node==2)
            {
                rear.Invisible=t.Sim.Now+190;t.Wait(1);
                return t.Sim.Sight(u,rear);
            }
            int old=rear.Hp;t.Press(Slot.R);t.Wait(80);
            return rear.Hp<old;
        }
        switch(node)
        {
            case 4:
                t.Press(Slot.W);t.Wait(31);
                return v.Revealed>t.Sim.Now;
            case 5:
                t.Press(Slot.E,new(1,2));
                return t.Sim.Owned(u,FieldKind.Footprints)!=null;
            case 6:
                t.Press(Slot.W,new(4,0));t.Wait(34);t.Press(Slot.Q,new(9,0));t.Wait(16);
                return v.Rooted>t.Sim.Now;
            case 7:
                t.Press(Slot.W,new(5,3));t.Wait(24);t.Press(Slot.W,new(5,-3));t.Wait(28);
                return v.Rooted>t.Sim.Now;
            case 8:case 9:
                u.Gauge=66;t.Press(Slot.E,new(0,1));t.Wait(16);
                if(node==8)return u.Gauge==66;
                t.Press(Slot.Q);t.Wait(5);
                u.Input=new(V.UnitY,default);t.Wait(1);
                return u.At.Y>1.5f;
            case 10:
                u.Input=new(V.UnitX,default);t.Wait(1);u.Input=new(-V.UnitX,default);t.Wait(1);
                t.Press(Slot.Q);int until=u.Action.End;t.Wait(14);
                return u.Action.End<until && u.Turn==0;
            default:
                var north=t.Sim.Spawn(Kind.Sera,2,new(0,-4));
                t.Press(Slot.Q);t.Wait(16);t.Press(Slot.Q,north.At);t.Wait(16);t.Press(Slot.Q);t.Wait(16);
                return north.Hp<north.MaxHp && v.Hp==2874;
        }
    }

    static bool SongNode(Loadout sheet,int node)
    {
        var t=new Trial(Kind.Sera,sheet,node==6?2:6);
        var u=t.Hero;var v=t.Victim;
        switch(node)
        {
            case 0:case 1:
                var mate=t.Sim.Spawn(Kind.Kael,1,new V(0,2));mate.Hp=500;
                t.Press(Slot.W,new V(0,1));t.Wait(13);
                if(node==1)return u.Shield>0;
                t.Wait(69);return mate.Hp==632;
            case 2:
                var next=t.Sim.Spawn(Kind.Kael,1,new V(4,0));next.Hp=500;
                t.Press(Slot.W,V.Zero);t.Wait(33);t.Press(Slot.E,next.At);t.Wait(56);
                return next.Hp==539;
            case 3:
                u.Hp=200;t.Press(Slot.R,V.Zero);int pulses=0;
                for(int i=1;i<=145;i++)
                {
                    t.Wait(1);if(t.Sim.Events.Any(x=>x.Spark==Spark.Burst && x.Slot==Slot.R))pulses++;
                }
                return pulses==2 && u.Hp>500;
            case 4:case 5:
                t.Press(Slot.Q);t.Wait(30);
                if(node==4)return t.Sim.Owned(u,FieldKind.Mistune)!=null;
                t.Wait(42);t.Press(Slot.Q);t.Wait(30);
                return v.Hp==2740 && t.Sim.Owned(u,FieldKind.Mistune)==null;
            case 6:
                var other=t.Sim.Spawn(Kind.Iven,2,new V(1,6));
                t.Press(Slot.Q);t.Wait(28);t.Press(Slot.E,other.At);t.Wait(10);
                return t.Sim.Owned(u,FieldKind.Mistune)?.Target==other.Id;
            case 7:
                var rival=t.Sim.Spawn(Kind.Sera,2,new V(1,0));u.Hp=450;
                t.Press(Slot.R);t.Wait(23);rival.Input=new(default,default,Slot.R);
                t.Wait(14);return rival.Stunned>t.Sim.Now && rival.Action.Ready && u.Hp==450;
            case 8:case 9:case 10:
                var runner=t.Sim.Spawn(Kind.Liora,1,new V(2,0));runner.Slow=266;runner.Hp=500;
                t.Press(Slot.E,new V(5,0));t.Wait(10);
                if(node==8)return runner.Quick>t.Sim.Now;
                if(node==10)return runner.Slow==0;
                t.Wait(15);t.Press(Slot.W,runner.At);t.Wait(15);
                int healed=runner.Hp;
                for(int i=0;i<13;i++){runner.Input=new(V.UnitY,default);t.Wait(1);}
                return runner.Hp==healed+46;
            default:
                t.Press(Slot.R);
                for(int i=0;i<48;i++){u.Input=new(V.UnitY,default);t.Wait(1);}
                var song=t.Sim.Owned(u,FieldKind.Song)!;
                return u.At.Y>3 && song.A==u.At && song.Radius<3.2f;
        }
    }
}
