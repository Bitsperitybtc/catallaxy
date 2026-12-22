using System;
using Catallaxy.World;
using Godot;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;
internal partial class Overlay
{
    void LoomBar()
    {
        for(int i=0;i<2;i++)
        {
            var stone=Sim.Stone(Me,i);
            float left=stone==null?0:(stone.End-Now)/(float)Max(1,stone.End-stone.Born);
            Meter(new(-127+118*i,-76,115,4),left,left<.18f?gold:aqua);
        }
    }

    void LoomSlot(Slot slot,Vector2 p,ActionStep next)
    {
        if(slot==Slot.W)
        {
            int charges=Battle.StoneCharges(Me,Now);
            int nextTick=charges==1?Me.StoneRefill:Me.Timers[(int)slot];
            float cooldown=Me.Kit!.SkillAt(slot,Me.Build).Rest;
            Meter(new(p.X-22,-63,44,3),charges==2?1:1-(nextTick-Now)/cooldown,aqua);
            var position=p+new Vector2(18,-10);
            DrawCircle(position,10,ink);
            DrawArc(position,9,-PI/2,-PI/2+Tau,18,charges>0?aqua:muted,1.3f,true);
            TextAt(charges.ToString(),position,14,charges>0?white:muted,false,1);
        }
        if(slot==Slot.Q && Me.TagEnd>Now)
        {
            for(int i=-1;i<=1;i++)Diamond(p+new Vector2(-19,-8+i*8),3.7f,gold);
        }
        if(next!=ActionStep.Follow)return;
        var prism=Sim.Owned(Me,FieldKind.Prism);
        var dome=Sim.Owned(Me,FieldKind.Dome);
        (int end,int life)=slot switch
        {
            Slot.Q when prism!=null=>(prism.End,prism.End-prism.Born),
            Slot.E=>(Me.AltEnd,137),
            Slot.R when dome!=null=>(dome.End-22,dome.End-dome.Born-22),
            _=>(Now,1)
        };
        float fraction=Max(0,end-Now)/(float)Max(1,life);
        Meter(new(p.X-22,-63,44,4),fraction,fraction<.23f?rose:gold);
    }

    void LoomGuide()
    {
        if(Pad.Panel!=Layer.Game || Me.Stunned>Now)return;
        if(Sim.Owned(Me,FieldKind.Prism) is {} echo)
        {
            bool valid=Sim.Validate(Me,new(default,Game.Aim,Slot.Q),ActionStep.Follow)==Outcome.Started;
            float fraction=(echo.End-Now)/(float)Max(1,echo.End-echo.Born);
            var tone=valid?gold:rose;
            var ray=Battle.Normal(Game.Aim-echo.A,echo.Move);
            var from=Point(echo.A,.06f);
            var cursor=Point(Game.Aim,.06f);
            var end=Point(echo.A+ray*1.98f,.06f);
            if(OnScreen(echo.A))
            {
                var arc=Ring(echo.A,1.16f,.12f,34,-PI/2,Tau*fraction);
                DrawPolyline(arc,ink,4.7f,true);
                DrawPolyline(arc,tone,2.4f,true);
                Line(from,end,ink,4.1f);Line(from,end,tone,1.92f);
                var dir=(end-from).Normalized();
                foreach(int i in new[]{-1,1})
                {
                    var q=end-9*dir+dir.Orthogonal()*i*6;
                    Line(q,end,ink,4.3f);Line(q,end,tone,2.2f);
                }
            }
            if(cursor.Y<671 && OnScreen(Game.Aim) && cursor.DistanceSquaredTo(from)>1296)
            {
                int n=echo.Power>=79?2:1;
                for(int i=0;i<n;i++)
                {
                    var p=cursor+new Vector2(-22-i*10,8);
                    Diamond(p,6.1f,ink);Diamond(p,4.3f,tone);
                }
            }
            string label=echo.Power switch
            {
                79=>"Doppelbrechung",65=>"Gegenzauber",53=>"Seitenwind",_=>"Nachbild"
            };
            FightPrompt(Slot.Q,valid?label:"Außer Sicht",tone,fraction,2.19f);
            return;
        }
        if(Sim.Next(Me,Slot.E)==ActionStep.Follow)
            FightPrompt(Slot.E,"Faden drehen",aqua,(Me.AltEnd-Now)/137f,2.19f);
        else if(Sim.Owned(Me,FieldKind.Dome) is {} dome && dome.End>Now+22 && Now>=dome.Born+36)
            FightPrompt(Slot.R,dome.Health<Battle.DomeHealth?"Kraft entladen":"Kuppel brechen",
                dome.Health<Battle.DomeHealth?gold:aqua,(dome.End-22-Now)/(float)(dome.End-dome.Born-58),2.19f);
    }

    void LoomAim(Slot slot)
    {
        var tone=SkillTone(slot);
        var aim=Game.Aim;
        var step=Sim.Next(Me,slot);
        var spec=Sim.Description(Me,slot,step);
        V ray=Battle.Normal(aim-Me.At,Me.Face);
        void Circle(V at,float r)=>Disc(at,r,Fade(tone,.59f),0);
        void Marker(V at,Color color)
        {
            var center=Point(at,.063f);
            Diamond(center,8,ink);Diamond(center,6,color);Diamond(center,2,ink);
        }
        if(slot==Slot.Q)
        {
            if(step==ActionStep.Follow && Sim.Owned(Me,FieldKind.Prism) is {} prism)
            {
                var dir=Battle.Normal(aim-prism.A,prism.Move);
                var path=Sim.FlightPath(prism.A,dir,Battle.EchoSpeed,Battle.EchoRange,spec.Width);
                Lane(path.A,path.B,path.Radius,gold,.17f);
                return;
            }
            Span<PathPart> parts=stackalloc PathPart[6];
            int n=Sim.PredictShard(Me,aim,parts);
            for(int i=0;i<n;i++)
            {
                var section=parts[i];
                var shade=i==0?tone:gold;
                if(i>0 && parts[i-1].To!=section.From)Line(Point(parts[i-1].To),Point(section.From),gold,2.3f);
                if(V.DistanceSquared(section.From,section.To)>.001f)
                    Lane(section.From,section.To,spec.Width,shade,.12f);
                if(section.Lens!=null)Marker(section.Pivot,gold);
            }
            return;
        }
        if(slot==Slot.W)
        {
            Circle(Me.At,Battle.StoneRange);
            var goal=Sim.Etch(Me,aim);
            Disc(goal,spec.Width,tone,.14f);
            Marker(goal,aqua);
            if((Sim.Stone(Me,1)??Sim.Stone(Me)) is {} previous)
            {
                Line(Point(previous.A),Point(goal),Fade(aqua,.77f),1.8f);
            }
            return;
        }
        if(slot is Slot.E or Slot.R)
        {
            var plan=Sim.Pattern(Me,slot,aim,step);
            if(plan.Stones<2 && step==ActionStep.First)Circle(Me.At,Battle.StoneRange);
            if(step==ActionStep.Follow && slot==Slot.E)Circle(plan.A,V.Distance(plan.A,plan.B));
            var area=slot==Slot.E?new Reach(plan.A,plan.B,Battle.ThreadWidth(plan.Stones)):Battle.Weave(Me,plan);
            Lane(area.A,area.B,area.Radius,plan.Stones==2?gold:tone,.13f);
            Marker(plan.A,aqua);Marker(plan.B,aqua);
            if(slot==Slot.R && Me.Build.B==4)
            {
                var dir=Battle.WaveDirection(plan.A,plan.B,ray);
                var shift=dir*(.178f*46);
                Lane(area.A+shift,area.B+shift,area.Radius,Fade(tone,.61f),.04f);
                foreach(var k in new[]{area.A,area.B,plan.Center})
                    Line(Point(k),Point(k+shift),aqua,2.1f);
            }
            return;
        }
        var end=Battle.Limit(Me.At,aim,spec.Reach);
        Circle(Me.At,spec.Reach);
        DrawShape(Me,Me.At,ray,end,spec,tone,.13f,0);
    }
}
