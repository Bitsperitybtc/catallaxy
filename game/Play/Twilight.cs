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
        if(u.Kind is not (Kind.Nyra or Kind.Orren or Kind.Thessa))return false;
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
        // Nyra's cuts leave the hand within a tenth of a second and her R is
        // etched into the ground stroke by stroke. A second outline only hides them.
        if(u.Kind==Kind.Nyra)
        {
            if(a.Slot==Slot.Q && a.Step==ActionStep.First)
                Lane(a.Origin,a.Origin+a.Direction*info.Reach,info.Width,tint,fill*.6f,phase);
            return true;
        }
        if(u.Kind==Kind.Thessa)
        {
            // Everything that lands later marks the ground itself, see ElementArt.cs.
            if(a.Slot==Slot.Q)Lane(a.Origin,a.Origin+a.Direction*info.Reach,info.Width,tint,fill*.5f,phase);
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
            case FieldKind.Mirage or FieldKind.Shadow or FieldKind.Moonblade or FieldKind.Phase or FieldKind.Venom or FieldKind.Reel or FieldKind.Dusk or
                FieldKind.Blaze or FieldKind.Scorch or FieldKind.Vortex or FieldKind.Shell or
                FieldKind.Essence or FieldKind.Eruption or FieldKind.Concord or
                FieldKind.Boulder or FieldKind.Ice or FieldKind.Mist or FieldKind.Current or FieldKind.Shock:
                return true; // see NightArt.cs
            case FieldKind.Scent:
                if(!enemy){Diamond(Point(f.A),4,c);Diamond(Point(f.B),4,c);Line(Point(f.A),Point(f.B),Fade(c,.68f));}
                return true;
            default:return false;
        }
    }
}
