using Godot;
using System;
using Catallaxy.World;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;
internal partial class Overlay
{
    static readonly Color lilac=new("de91ff"),skyBlue=new("7cd8ff");
    void CurvedKnife(Vector2 c,float r,float a,Color tint,float alpha)
    {
        var rim=Vector2.Right.Rotated(a)*r;
        var start=c+rim;var inner=start;
        for(int i=1;i<=16;i++)
        {
            float t=i/16f;
            Vector2 v=rim.Rotated(t*4.15f),next=c+v,inside=next-v*(.28f*Sin(t*PI));
            Triangle(start,next,inner,Fade(tint,.78f*alpha));
            Triangle(inner,next,inside,Fade(tint,alpha));
            Line(next,start,Fade(pale,alpha),1.75f);
            start=next;inner=inside;
        }
    }

    bool TwilightWarning(Unit u,ActionState a,Color tint,float phase,float fill)
    {
        if(u.Kind is not (Kind.Nyra or Kind.Orren))return false;
        var info=Sim.Description(u,a.Slot,a.Step);
        if(u.Kind==Kind.Orren && a.Slot==Slot.E)
        {
            Line(Point(u.At),Point(a.Goal),tint,2);
            Disc(a.Goal,info.Width,tint,fill);
            return true;
        }
        if(u.Kind==Kind.Orren && a.Slot==Slot.R && u.Build.B!=4)
        {
            var flank=Battle.Side(a.Direction);
            for(int i=-2;i<=2;i++)
            {
                var place=u.At+a.Direction*(1.54f-.075f*i*i)+flank*(i*2.18f);
                Line(Point(place-flank*.84f),Point(place+flank*.84f),tint,4);
                Diamond(Point(place+a.Direction*phase*.46f),3+phase*3,tint);
            }
            return true;
        }
        if(u.Kind==Kind.Nyra && a.Slot==Slot.R)
        {
            var p=Point(a.Goal,.047f);
            var col=Sim.Enemies(Me,u)?rose:lilac;
            float radius=info.Width*Game.Zoom;
            // The stationary rim lives under the characters.
            for(int i=0;i<4;i++)
            {
                var v=Battle.Rotate(V.UnitX,phase*1.52f+i*PI*.5f);
                Line(p+Offset(v*info.Width*(1.28f-.28f*phase)),p+Offset(v*info.Width*.66f),pale,2.3f);
            }
            Diamond(p,5,pale);
            CurvedKnife(Point(a.Goal,2.85f),radius*(.37f+.16f*phase),-3.1f+2.6f*phase,col,.28f+.6f*phase);
            if(!Config.Reduced)
            {
                var arrival=Point(a.Goal,1.4f);
                var from=Point(a.Origin,1.56f);
                for(int j=0;j<7;j++)
                {
                    float t=(phase+.153f*j)%1;
                    Diamond(from.Lerp(arrival,t)+Vector2.Up*(25*Sin(t*PI)),2.9f,Fade(col,t));
                }
            }
            return true;
        }
        if(a.Slot is Slot.D or Slot.F && u.Kind==Kind.Nyra && u.Build.Technique(a.Slot) is 2 or 5)
        {
            var side=Battle.Side(a.Direction)*info.Width;
            Lane(a.Goal-side,a.Goal+side,u.Build.Technique(a.Slot)==2?.43f:.36f,tint,fill,phase);
            return true;
        }
        return false;
    }

    void TwilightAura(Unit u)
    {
        if(u.Kind==Kind.Orren && u.Action.Slot==Slot.W)
        {
            var c=Sim.Enemies(Me,u)?rose:skyBlue;
            var angle=Atan2(u.Face.Y,u.Face.X);
            float limit=Acos(.47f);
            DrawPolyline(Ring(u.At,1.38f,.51f,15,angle-limit,2*limit),c,3.8f,true);
            if(u.Build.A>=2)
            {
                var wing=Battle.Side(u.Face);
                for(int s=-1;s<=1;s+=2)
                {
                    var p=u.At-u.Face*3.76f+wing*(s*2.286f);
                    Line(Point(u.At+wing*s*1.12f),Point(p),Fade(c,.77f),1.75f);
                    Diamond(Point(p),4.77f,c);
                }
            }
        }
        if(u.Kind==Kind.Nyra && u==Me && Sim.Owned(u,FieldKind.Shadow)!=null)
            DrawPolyline(Ring(u.At,.78f,.048f,18,Now*.084f,4.14f),mint,3.17f,true);
        if(Me.FlankId==u.Id && Me.FlankEnd>Now)
        {
            var top=Point(u.At,1.61f)+Vector2.Left*17;
            if(Me.Kind==Kind.Nyra)CurvedKnife(top,8,-.52f,lilac,.97f);
            else {Diamond(top,8,gold);Diamond(top,4,ink);}
        }
    }
    bool TwilightField(Field f,Unit owner,bool enemy)
    {
        float life=Min(1,(f.End-Now)/24f);
        var c=enemy?rose:owner.Kind==Kind.Nyra?lilac:skyBlue;
        if(f.Silenced>Now)
        {
            var x=Point((f.A+f.B)*.5f,.5f);
            Disc((f.A+f.B)*.5f,f.Radius,muted,0);
            Line(x-new Vector2(8,8),x+new Vector2(8,8),gold,2.65f);
            Line(x-new Vector2(8,-8),x+new Vector2(8,-8),gold,2.65f);
            return true;
        }
        if(f.Exposed>Now)
        {
            var x=Point((f.A+f.B)*.5f,.82f);
            Diamond(x,8.5f,gold);Diamond(x,5,ink);
        }
        switch(f.Kind)
        {
            case FieldKind.Wall:
            {
                var mid=(f.A+f.B)/2;
                var side=Battle.Side(f.Move)*f.Radius;
                var p=Point(mid+.36f*f.Move);
                var left=Point(f.A-side);var right=Point(f.B+side);
                var rear=Offset(f.Move)*.91f;
                DrawColoredPolygon([left,right,right-rear,left-rear],Fade(c,Now<f.Start?.062f:.21f));
                Line(left,right,Fade(c,Now<f.Start?.44f:.97f),4);
                if(f.Start<=Now)
                {
                    Line(left-rear,right-rear,Fade(c,.87f*life),1.85f);
                    Diamond(Point(mid)-rear,3.8f,Fade(pale,life));
                }
                Line(p,Point(f.A),c,1.3f);Line(p,Point(f.B),c,1.3f);
                if(f.Health<172 || life<1)
                    Meter(new(Point(mid,2.11f)-Vector2.Right*16,new(32,3)),Min(life,f.Health/172f),c);
                return true;
            }
            case FieldKind.Escort:Lane(f.A,f.B,f.Radius,Fade(c,life),.044f,(Now%40)/40f);return true;
            case FieldKind.Mirage:
            case FieldKind.Shadow:
            {
                bool picked=!enemy && owner==Me && Sim.Shadow(owner,Game.Aim)==f;
                Disc(f.A,f.Radius,picked?gold:c,.21f,2);
                var a=owner.Action;
                if(a is {Slot:Slot.E,Landed:false} && a.Target==f.Id)
                {
                    float t=Math.Clamp((Now-a.Start)/13f,0,1);
                    var p=Point(f.A,1.18f);var origin=Point(owner.At,1.12f);
                    Vector2 dir=(p-origin).Normalized().Orthogonal();
                    for(int i=-1;i<=1;i+=2)
                    {
                        Vector2 prev=origin;
                        for(int j=1;j<=16;j++)
                        {
                            float fwd=j/16f;
                            var q=origin.Lerp(p,fwd)+dir*(i*Sin(fwd*PI)*(1-t)*57);
                            Line(prev,q,Fade(c,.33f+.6f*fwd),2.52f);prev=q;
                        }
                    }
                    CurvedKnife(p,Game.Zoom*(1.14f-t*.82f),t*4,c,.81f);
                    Light(p,Game.Zoom*t*1.7f,Fade(c,.7f));
                }
                else if(picked)Diamond(Point(f.A,2.98f),5,gold);
                return true;
            }
            case FieldKind.Scent:
                if(!enemy){Diamond(Point(f.A),4,c);Diamond(Point(f.B),4,c);Line(Point(f.A),Point(f.B),Fade(c,.68f));}
                return true;
            case FieldKind.Dark:
                Disc(f.A,f.Radius,c,f.Start>Now?.073f:.24f);
                if(Now<f.Start)Disc(f.A,f.Radius*(f.Start-Now)/24f,lilac,0);
                return true;
            case FieldKind.Wire:
            {
                var a=Point(f.A,.25f);var b=Point(f.B,.25f);
                Line(a,b,Fade(c,Now<f.Start?.59f:.99f),2);
                Diamond(a,5,c);Diamond(b,5,c);return true;
            }
            case FieldKind.Shroud:
                Lane(f.A,f.B,f.Radius,c,.1f);
                for(int j=0;j<17;j++)
                {
                    float t=(Now*.011f+j*.347f)%1;
                    var p=Point(V.Lerp(f.A,f.B,j/16f),.22f+1.62f*t);
                    DrawCircle(p,Game.Zoom*(.49f+.25f*t),Fade(new("282043"),.67f*life*(1-t*t)));
                    if(j%3==0)Diamond(p,3,Fade(c,life*(1-t)));
                }
                return true;
            default:return false;
        }
    }
}
