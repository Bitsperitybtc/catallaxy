using Godot;
using System;
using Catallaxy.World;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;
internal partial class Overlay
{
    static readonly Color laurel=new("c4f473"),copper=new("ffa948");

    void Paw(Vector2 at,float k,Color c,float angle=0)
    {
        DrawCircle(at+Vector2.Down.Rotated(angle)*3*k,k*5.7f,c);
        for(int i=-2;i<=2;i++)
        {
            if(i==0)continue;
            var v=(Vector2.Up*(Abs(i)==2?1:7)+Vector2.Right*(i*4.86f)).Rotated(angle);
            DrawCircle(at+v*k,k*2.7f,c);
        }
    }
    void Wheel(Vector2 p,float r,float a,Color c)
    {
        DrawArc(p,r*.78f,0,Tau,18,c,r*.22f,true);
        for(int i=0;i<8;i++)
        {
            var d=Vector2.Right.Rotated(i*PI/4+a);
            Line(p+d*r*.76f,p+d*r*1.141f,c,r*.272f);
        }
        Diamond(p,r*.439f,c,1);
    }
    void HuntLane(V start,V end,Color c,float phase,float fill,bool paw)
    {
        // The two actual hit zones are painted on the 3D floor.
        float offset=Min(1,phase*1.48f);
        var middle=V.Lerp(start,end,offset);
        var spot=Point(middle,.23f);
        if(paw)Paw(spot,.712f,pale,Atan2(end.Y-start.Y,end.X-start.X)+PI/2);
        else Diamond(spot,6,pale);
        if(Crowded)return;
        var d=Battle.Normal(end-start,V.UnitX);
        for(int i=0;i<2;i++)
        {
            var delta=Battle.Side(d)*(i==0?1:-1)*.84f;
            Line(Point(start+delta),Point(middle+delta),Fade(pale,.68f),2.35f);
        }
    }
    bool PartnerForecast(Unit u,ActionState a,Color tint,float phase,float fill)
    {
        bool enemy=Sim.Enemies(Me,u);
        if(u.Kind is Kind.Lynx or Kind.Fenna && a.Slot==Slot.R)
        {
            if(u.Player && (u.Build.B==4 || u.Build.C==4))return false;
            HuntLane(a.Origin,a.Goal,enemy?tint:u.Pet?mint:laurel,phase,fill,u.Pet);
            return true;
        }
        if(u.Kind==Kind.Fenna && a.Slot==Slot.W)
        {
            Disc(a.Goal,2.31f,tint,fill);
            Paw(Point(a.Goal,.4f),.86f,tint);
            return true;
        }
        if(u.Kind!=Kind.Tamo || Sim.Follower(u) is not {} device || a.Slot!=Slot.R &&
            !(a.Slot is Slot.D or Slot.F && u.Build.Technique(a.Slot)==1))return false;
        var spec=Sim.Description(u,a.Slot,a.Step);
        if(!enemy)tint=copper;
        if(spec.Shape==Shape.Ray)
        {
            if(a.Slot!=Slot.R)Lane(device.At,a.Goal,spec.Width,tint,fill,phase);
            var shot=V.Lerp(device.At,a.Goal,phase);
            var width=Offset(Battle.Side(a.Direction)*spec.Width);
            Line(Point(shot)-width,Point(shot)+width,Fade(pale,.87f),2.5f);
            if(!Config.Reduced)
            {
                var off=Offset(Battle.Side(a.Direction)*(spec.Width+(1-phase)*.86f));
                Line(Point(device.At,1.04f)-off,Point(a.Goal,1.04f)-off,Fade(tint,.44f),1.38f);
                Line(Point(device.At,1.04f)+off,Point(a.Goal,1.04f)+off,Fade(tint,.44f),1.38f);
            }
        }
        else if(u.Build.B==4)
        {
            var tip=device.At+device.Course*.94f;
            V flank=Battle.Side(device.Course)*spec.Width;
            Lane(tip-flank,tip+flank,.19f,tint,fill);
        }
        else if(u.Build.C==4)Disc(device.At,spec.Width,mint,.12f);
        else if(a.Slot!=Slot.R)DrawShape(u,device.At,a.Direction,device.At,spec with {Shape=Shape.Arc,Reach=Battle.MechanismReach,Width=Battle.MechanismArc},tint,fill,phase);
        var c=Point(device.At,2.31f);
        Wheel(c,6+phase*9,phase*1.75f,tint);
        Light(c,18+phase*28,Fade(tint,.74f));
        return true;
    }
    void PartnerAura(Unit p)
    {
        if(!p.Pet || !Sim.Live(p.Owner,out var owner))return;
        bool self=p.Owner==Me.Id,enemy=Sim.Enemies(Me,p);
        var c=enemy?rose:p.Kind==Kind.Lynx?laurel:copper;
        if(p.Kind==Kind.Lynx)
        {
            if(!enemy && self && owner.ChainTime>Now)
            {
                var a=Point(p.At,.8f);var b=Point(owner.At,1.01f);
                if(owner.ChainStep==2)(a,b)=(b,a);
                if(!Config.Reduced)
                {
                    for(int i=0;i<4;i++)
                    {
                        float q=(Now/42f+.25f*i)%1;
                        Diamond(a.Lerp(b,q)+Vector2.Up*18*Sin(q*PI),2.76f,Fade(mint,Sin(q*PI)));
                    }
                }
            }
            if(self && p.Duty is Duty.Watch or Duty.Pounce or Duty.Patrol)
                Paw(Point(p.Anchor,.02f),.63f,Fade(gold,.73f));
            return;
        }
        float r=Battle.MechanismReach,a0=Battle.MechanismArc;
        var dir=p.Bearing;
        if(p.Duty is Duty.Station or Duty.Salvo && p.Muted<=Now &&
           (self || enemy && (Battle.InCone(p,Me.At) || Game.Focus==p.Id)))
        {
            float a=Atan2(dir.Y,dir.X);
            var color=Fade(c,p.Duty==Duty.Salvo?.914f:.56f);
            DrawPolyline(Ring(p.At,r,.03f,34,a-a0,2*a0),color,1.6f,true);
            for(int i=-1;i<=1;i+=2)
            {
                var limit=Battle.Rotate(dir,a0*i);
                Line(Point(p.At+limit*.71f),Point(p.At+limit*r),color,1.3f);
            }
        }
        if(p.Duty==Duty.Cooling || p.Muted>Now)
        {
            var top=Point(p.At,1.663f);bool mute=p.Muted>Now;
            var color=mute?muted:rose;
            Disc(p.At,1.13f,color,.089f,2.3f);
            for(int i=-1;i<=1;i++)
            {
                float q=(Now*.041f+.29f*(1+i))%1;
                float age=1-q;
                var start=top+new Vector2(11*i+5*Sin(7*q),-29*q);
                if(!Config.Reduced)Line(start,start+new Vector2(5*Sin(q*9),8),Fade(color,age),4*age+1);
            }
            var pt=top+new Vector2(29,0);
            TextAt(mute?"×":"!",pt,21,color,true,1,0,true);
        }
    }

    bool PartnerField(Field f,Unit owner,bool enemy)
    {
        if(owner.Kind is not (Kind.Fenna or Kind.Tamo))return false;
        var c=enemy?rose:owner.Kind==Kind.Fenna?laurel:copper;
        var p=Point(f.A,.02f);
        float age=Now-f.Born;
        float life=Min(1,(f.End-Now)/30f);
        switch(f.Kind)
        {
            case FieldKind.Cover:
                Line(Point(f.A),Point(f.B),c,f.Power>0?4.7f:2);
                for(int i=0;i<=4;i++)Diamond(Point(V.Lerp(f.A,f.B,i/4f)+f.Move*.24f),3,c);
                if(f.Power>0)Meter(new(Point((f.A+f.B)/2,1.62f)-new Vector2(21,3),new(42,4)),f.Health/308f,c);
                return true;
            case FieldKind.Blast or FieldKind.Charge:
                Disc(f.A,f.Radius,c,.105f,1.83f);
                if(f.Start>Now)Disc(f.A,f.Radius*(f.Start-Now)/(f.Start-f.Born),white,0,1.84f);
                Wheel(p,10,age*.081f,c);return true;
            case FieldKind.Crossing:
                Disc(f.A,f.Radius,c,.134f);
                Lane(f.A,f.B,.29f,c,.081f,age*.034f%1);
                Disc(f.B,.57f,Fade(c,.79f),.13f);
                if(!enemy && Sim.PadAt(Me)==f)
                    TextAt(Keys.Label(Button.Use)+"   Sprung",p+new Vector2(0,39),17,pale,true,1,0,true);
                return true;
            case FieldKind.Footprints:
                if(!enemy)
                {
                    Paw(p,.48f,Fade(pale,life));
                    if(f.Move!=default)Line(p,p+Offset(f.Move*.75f),Fade(laurel,life),2);
                }
                return true;
            case FieldKind.Tracks or FieldKind.Search or FieldKind.Scout:
                if(enemy && f.Kind==FieldKind.Tracks)return true;
                var d=Battle.Rotate(V.UnitX,age*.058f);
                DrawPolyline(Ring(f.A,f.Radius,.045f,41,age*.058f-1.6f,1.6f),Fade(c,.69f*life),2,true);
                Disc(f.A,f.Radius,Fade(c,.455f*life),.02f);
                Line(p,Point(f.A+d*f.Radius),Fade(c,.58f*life),1.35f);return true;
            case FieldKind.Brush:
                Disc(f.A,f.Radius,Fade(c,.41f*life),.031f);
                return true;
            case FieldKind.Refuge or FieldKind.Perch or FieldKind.Mender:
                Disc(f.A,f.Radius,enemy?rose:mint,.047f,1.85f);
                for(int j=0;j<6;j++)
                {
                    var q=Point(f.A+Battle.Rotate(V.UnitX,j*PI/3+age*.003f)*f.Radius,.19f);
                    if(f.Kind==FieldKind.Mender)
                    {
                        Line(q+Vector2.Up*6,q+Vector2.Down*6,mint,3);
                        Line(q+Vector2.Left*6,q+Vector2.Right*6,mint,3);
                    }
                    else Diamond(q,4.87f,c);
                }
                return true;
        }
        return false;
    }
}
internal partial class Overlay
{
    bool PartnerShot(Shot s,Unit owner)
    {
        if(s.Kind is not (ShotKind.Javelin or ShotKind.Cinder or ShotKind.Manual or ShotKind.Dart or ShotKind.Turret) &&
           !(s.Kind==ShotKind.Basic && owner.Kind==Kind.Tamo))return false;
        bool spear=s.Kind==ShotKind.Javelin;
        bool sun=s.Kind==ShotKind.Manual && s.Pierces;
        var col=Sim.Enemies(Me,owner)?rose:spear?laurel:s.Child?mint:copper;
        var axis=Battle.Normal(s.Velocity,owner.Face);
        float y=owner.Player?1.31f:.83f;
        var tip=Point(s.At,y);
        var d=Offset(axis);
        var side=Offset(Battle.Side(axis))*.175f;
        var back=tip-d*(sun?3.48f:spear?1.6f:1.04f);
        Light(tip,sun?63:23,Fade(col,.9f));
        Line(back,tip,Fade(col,.45f),sun?16:6);
        Line(back,tip,pale,sun?4.8f:1.98f);
        if(sun || spear)
        {
            for(int i=-1;i<=1;i+=2)
            {
                var off=side*i;
                var cheek=tip+off-d*.39f;
                Triangle(tip,cheek,tip-d*.931f,i<0?col:pale);
                Line(cheek,tip,col,1.9f);
                if(sun)Line(back+off*1.78f,tip+off,Fade(col,.76f),2.71f);
            }
        }
        else
        {
            Diamond(tip,6,col);
            Diamond(tip,3.8f,pale);
        }
        return true;
    }

    bool PartnerFlash(Flash f,Unit? source,bool friend,int age)
    {
        if(source==null || source.Kind is not (Kind.Fenna or Kind.Tamo or Kind.Turret or Kind.Lynx))return false;
        bool cat=source.Kind is Kind.Fenna or Kind.Lynx;
        var col=friend?cat?source.Pet?mint:laurel:copper:rose;
        if(f.Spark==Spark.Burst && f.Slot==Slot.R)
        {
            int length=cat?33:39;
            if(age>length)return true;
            float t=age/(float)length,q=1-t;
            var center=Point(f.At,.39f);
            Light(center,(1.2f+1.65f*q)*Game.Zoom,Fade(col,q));
            if(cat)
            {
                // Both launch trails dissipate independently after impact.
                V at=f.At;
                if(source.Action is {Slot:Slot.R} jump && jump.Start<=f.Tick)at=jump.Origin;
                if(at!=f.At)
                {
                    Vector2 rim=Offset(Battle.Side(Battle.Normal(f.At-at,V.UnitX)));
                    for(int i=-1;i<=1;i+=2)
                    {
                        Vector2 from=Point(at,.52f);
                        for(int j=1;j<=16;j++)
                        {
                            float u=j/16f;
                            var p=Point(V.Lerp(at,f.At,u),.47f+Sin(u*PI)*1.48f*q)+rim*(i*.38f*q);
                            Line(from,p,Fade(i<0?pale:col,q),1.2f+4.1f*q);
                            from=p;
                        }
                    }
                }
                for(int i=0;i<3;i++)
                {
                    var r=1.28f+(.54f*i+1.49f)*t;
                    var angle=i*Tau/3+t*2.7f;
                    DrawPolyline(Ring(f.At,r,.083f+q*.5f,23,angle,.59f+q*1.03f),Fade(col,q),1.06f+4.36f*q,true);
                }
                if(!Config.Reduced)
                    for(int i=0;i<17;i++)
                    {
                        float a=i*2.437f+f.Tick*.09f;
                        var d=new V(Cos(a),Sin(a));
                        var p=Point(f.At+d*(.22f+(i%3+.96f)*Sqrt(t)),.34f+(1.32f+i*.133f)*Sin(t*PI));
                        var wing=Offset(Battle.Side(d)*(.182f*q));
                        var axis=Offset(d)*.52f*q;
                        Triangle(p-axis,p+wing,p+axis,Fade(col,q));Triangle(p-axis,p-wing,p+axis,Fade(pale,q));
                    }
            }
            else
            {
                float radius=.9f+Sqrt(t)*2.1f;
                Disc(f.At,radius,Fade(col,q),0,1.29f+q*3);
                for(int i=0;i<12;i++)
                {
                    var d=Battle.Rotate(V.UnitX,i*PI/6+.19f*t);
                    var p=Point(f.At+d*radius,.45f);
                    Line(p,p-Offset(d)*q*.73f,Fade(i%2==0?col:pale,q),1.29f+5.71f*q);
                }
                if(!Config.Reduced)
                    for(int i=0;i<9;i++)
                    {
                        float a=i*Tau/9+.1f;
                        var p=Point(f.At+new V(Cos(a),Sin(a))*(1.9f*Sqrt(t)),
                            .7f+(i*.27f+1.17f)*Sin(t*PI));
                        Light(p,15*q,Fade(col,q));Wheel(p,8.52f*q+.17f,t*(i%3+3),Fade(col,q));
                    }
            }
            return true;
        }
        if(f.Spark==Spark.Cut && source.Kind==Kind.Lynx)
        {
            if(age>13)return true;
            var p=Point(f.At+f.Direction,.78f);
            float t=age/13f;
            for(int i=-1;i<=1;i++)
                DrawArc(p+new Vector2(i*6,2*i),(.64f+.39f*t)*Game.Zoom,-2.89f+t*2.3f,-.64f+t*2.3f,15,Fade(col,1-t),2,true);
            return true;
        }
        return false;
    }
}
