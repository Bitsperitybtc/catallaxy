using Godot;
using System;
using Catallaxy.World;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;
internal partial class Overlay
{
    void Feather(Vector2 root,Vector2 tip,Color hue,float width)
    {
        Vector2 d=tip-root;
        if(d.LengthSquared()<6)return;
        var across=d.Normalized().Orthogonal()*width;
        Triangle(root,root+d*.435f+across,tip,hue);
        Triangle(root,root+d*.329f-across,tip,Fade(pale,hue.A));
        Line(root-d*.27f,root+d*.85f,Fade(gold,hue.A),1.25f);
    }

    void RoleAura(Unit u,Puppet model)
    {
        if(u.Kind!=Kind.Liora || model.Body==null)return;
        var palm=Game.Screen(model.Body.Grip);
        Color color=Sim.Enemies(Me,u)?rose:mint;
        var a=u.Action;
        bool ultimate=a.Slot==Slot.R && a.Impact>Now;
        if(ultimate)
        {
            float time=(Now-a.Start)/(float)(a.Impact-a.Start);
            Light(palm,Game.Zoom*(1+time),Fade(color,.72f));
            if(u==Me && Battle.CanReaim(u,Now))
            {
                V resight=Battle.AngleAfterAdjustment(u,Game.Aim);
                var desired=Sim.FlightPath(a.Origin,resight,Battle.ArrowStep,Battle.ArrowRange,
                    Sim.Description(u,Slot.R,a.Step).Width);
                var dot=Point(desired.B);
                var start=Point(desired.A+resight*1.35f);
                if(V.Dot(resight,a.Direction)<.99996f)
                {
                    for(int i=1;i<=21;i++)
                        Line(start.Lerp(dot,(i-.51f)/21),start.Lerp(dot,i/21f),Fade(gold,.86f),2);
                    Diamond(dot,5.7f,ink);Diamond(dot,4,gold);
                }
            }
            return;
        }
        if(u.DrawFrom<=0)return;
        bool full=u.Gauge==100;
        bool late=u.Peak>0 && !full;
        var tip=Game.Screen(model.Body.PointOfArrow);
        var tail=Game.Screen(model.Body.Nock);
        Color tint=full?gold:late?rose:color;
        float charge=u.Gauge*.01f;
        Line(tail,tip,Fade(tint,.54f),full?4:2.4f);
        Line(tail,tip,pale,1.3f);
        if(!Config.Reduced)Light(tip,14+charge*15,Fade(tint,full?.94f:.61f));
        Diamond(tip,full?5.8f:3.1f,tint);
        if(u!=Me)
        {
            if(full)Disc(u.At,.93f,tint,0,2.1f);
            return;
        }
        var point=Point(u.At)+Vector2.Down*(Game.Zoom*.63f+16);
        float amount=full?Math.Clamp(1-(Now-u.Peak)/14f,0,1):charge;
        for(int i=-1;i<=1;i+=2)
        {
            var edge=point+Vector2.Right*(i*41);
            Line(edge,point,Fade(ink,.98f),7.4f);
            Line(edge,edge.Lerp(point,amount),tint,3.8f);
            Diamond(edge,4.4f,ink);Diamond(edge,2.5f,white);
        }
        Diamond(point,full?7.5f:5.7f,ink);
        Diamond(point,full?5.3f:3.4f,tint);
        if(full || late)
        {
            var word=point+Vector2.Down*18;
            Box(new(word-new Vector2(late?53:28,10),new(late?106:56,21)),Fade(ink,.94f),Fade(tint,.81f),6,1);
            TextAt(full?"Jetzt":"Überzogen",word,15,full?gold:white,false,1,106);
        }
    }

    void RoleField(Field f,Unit owner,bool enemy)
    {
        var col=enemy?rose:mint;
        float age=Now-f.Born;
        var p=Point(f.A,.092f);
        switch(f.Kind)
        {
            case FieldKind.Tripwire:
                Lane(f.A,f.B,f.Radius,col,.042f);
                Line(Point(f.A,.4f),Point(f.B,.4f),gold);
                Diamond(Point(f.A,.4f),7,gold);Diamond(Point(f.B,.4f),7,gold);
                break;
            case FieldKind.Trap:
                Disc(f.A,f.Radius,col,.05f,2);
                for(int i=0;i<5;i++)
                {
                    float rot=i*Tau/5+.11f;
                    var pt=p+Offset(new V(Cos(rot),Sin(rot))*f.Radius);
                    Triangle(pt,pt.Lerp(p,.3f)+Vector2.Left*3,pt.Lerp(p,.3f)+Vector2.Right*3,col);
                }
                if(f.Start>Now)Disc(f.A,f.Radius*(f.Start-Now)/19f,gold,0);
                break;
            case FieldKind.Feather:
                AngleGuide(f,owner);break;
            case FieldKind.Sightline:
                if(!enemy && age<36)
                {
                    var perp=Battle.Side(Battle.Normal(f.B-f.A,owner.Face))*f.Radius;
                    for(int lineSide=-1;lineSide<=1;lineSide+=2)
                        Line(Point(f.A+lineSide*perp),Point(f.B+lineSide*perp),Fade(mint,.54f*(1-age/36)));
                }
                break;
            case FieldKind.Footprints:
                if(f.Power>0)break;
                for(int j=0;j<6;j++)
                {
                    if(age<(f.End-f.Born)*j/6f)continue;
                    var foot=Point(V.Lerp(f.A,f.B,(j+.75f)/6))+Vector2.Left*(j%2==0?4:-4);
                    Diamond(foot,3.8f,Fade(col,.62f));
                }
                break;
            case FieldKind.Beacon:
                float axis=Atan2(f.B.Y-f.A.Y,f.B.X-f.A.X);
                var fan=Ring(f.A,7.88f,.076f,21,axis-Battle.FanAngle,2*Battle.FanAngle);
                float fade=(1-Mathf.SmoothStep(67,112,age));
                DrawPolyline(fan,Fade(col,fade*.53f),1.6f,true);
                if(age<28)
                    for(int j=-2;j<=2;j++)
                    {
                        var dir=Battle.Rotate(Battle.Normal(f.B-f.A,owner.Face),j*.131f);
                        Line(Point(f.A+dir*.85f),Point(f.A+dir*7.66f),Fade(col,.7f*(1-age/28)),1.6f);
                    }
                break;
            case FieldKind.Telltale:
                if(f.Power!=0)Disc(f.A,f.Radius,Fade(col,.74f),.08f);
                else Diamond(Point(f.A,3.28f),6,col);break;
            case FieldKind.Lullaby:
                Diamond(Point(f.A,.79f+.13f*Sin(age*.064f)),6,gold);break;
            case FieldKind.Heal:
                Color comfort=enemy?new("ffd29b"):mint;
                for(int j=0;j<8;j++)
                    DrawPolyline(Ring(f.A,f.Radius,.065f,8,j*PI*.25f+.031f,PI*.21f),Fade(comfort,.71f),1.85f,true);
                var sign=p+Vector2.Right*Game.Zoom*f.Radius*.83f;
                Line(sign+Vector2.Left*6,sign+Vector2.Right*6,ink,5);
                Line(sign+Vector2.Up*6,sign+Vector2.Down*6,ink,5);
                Line(sign+Vector2.Left*6,sign+Vector2.Right*6,comfort,2.4f);
                Line(sign+Vector2.Up*6,sign+Vector2.Down*6,comfort,2.4f);break;
            case FieldKind.Mistune:
                var tag=Point(f.A,3.11f);Diamond(tag,8,col);Line(tag,tag+new Vector2(8,-18),col,2.3f);break;
        }
    }

    bool RoleShot(Shot s,Color color)
    {
        if(s.Kind==ShotKind.Bell)return true;
        if(Sim.At(s.Owner)?.Kind==Kind.Liora)
        {
            if(!Config.Reduced)Light(Point(s.At,1.26f),s.Kind==ShotKind.Longshot?43:16,Fade(color,.62f));
            return true;
        }
        return false;
    }
}
