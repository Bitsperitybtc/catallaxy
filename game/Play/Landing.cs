using System;
using Catallaxy.World;
using Godot;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;
internal partial class Overlay
{
    void Response(Flash f,int age,bool detailed,bool friend)
    {
        if(age>25 || !detailed && age>9)return;
        float z=Game.Zoom;
        bool healing=f.Spark==Spark.Heal;
        var center=Point(f.At,1.31f);
        var direction=Offset(Battle.Normal(f.Direction,V.UnitX)).Normalized();
        bool close=f.Actor==Me.Id || f.Target==Me.Id;
        float alpha=close?1:detailed?.83f:.51f;
        float t=age/25f;
        if(healing)
        {
            if(!detailed)return;
            for(int i=0;i<3;i++)
            {
                var pts=new Vector2[8];
                for(int j=0;j<8;j++)
                {
                    float d=t-j*.013f;
                    float a=Tau*i/3+4.23f*d;
                    var baseP=f.At+new V(Cos(a),Sin(a))*(1.12f-.71f*d);
                    pts[j]=Point(baseP,.28f+2.56f*d);
                }
                float brightness=Sin(PI*Mathf.SmoothStep(-.2f,1,t))*alpha;
                DrawPolyline(pts,Fade(mint,brightness),2.6f,true);
                Diamond(pts[0],4.7f*brightness,pale);
                Light(pts[0],18,Fade(mint,brightness*.57f));
            }
            return;
        }
        if(f.Spark==Spark.Slipped)
        {
            float r=.77f+1.31f*t;
            var angle=Atan2(f.Direction.Y,f.Direction.X);
            for(int i=0;i<2;i++)
            {
                var arc=Ring(f.At,r,.29f+i*.55f,15,angle+PI*(.51f+i*.33f),PI*.54f);
                DrawPolyline(arc,Fade(mint,alpha*(1-t)),1.92f*(1-t)+.37f,true);
            }
            return;
        }
        if(f.Spark==Spark.Absorbed)
        {
            float a=Atan2(-f.Direction.Y,-f.Direction.X);
            var arc=Ring(f.At,.91f-.17f*Sin(PI*t),.91f,20,a-1.42f,2.84f);
            float fade=(1-t)*alpha;
            for(int i=0;i<5;i++)
            {
                Vector2 u=arc[i*4],v=arc[(i+1)*4];
                var up=Vector2.Up*z*(.72f-t*.2f);
                DrawColoredPolygon([u+up,v+up,v-up,u-up],Fade(aqua,fade*(i==2?.4f:.19f)));
                Line(u+up,v+up,Fade(pale,fade),2.3f);
                Line(u-up,v-up,Fade(aqua,fade),2.2f);
                Line(v-up,v+up,Fade(iceWard,fade*.56f),1.3f);
            }
            Light(arc[10],z*1.41f,Fade(aqua,.78f*fade));
            return;
        }
        if(age>=14 || Sim.At(f.Actor)?.Kind==Kind.Nyra && f.Spark==Spark.Contact)return; // cold cuts, see NightArt.cs
        float force=Mathf.SmoothStep(29,148,f.Amount);
        float speed=1-Mathf.SmoothStep(0,14,age);
        var tint=!friend?rose:Sim.At(f.Actor)?.Kind switch
        {Kind.Iven=>aqua,Kind.Liora=>mint,Kind.Sera=>new Color("ffe198"),_=>new Color("ffa14e")};
        var c=center-direction*.186f*z;
        float length=z*(.72f+.54f*force);
        Light(c,length*1.63f*speed,Fade(tint,speed*alpha));
        if(!detailed && !close)return;
        float rot=f.Tick%2==0?-.63f:.57f;
        if(f.Slot==Slot.Basic && Sim.At(f.Actor)?.Kit?.Reach>4)rot=.05f;
        var axis=direction.Rotated(rot);
        void Stroke(Vector2 dir,float k,bool bright)
        {
            Vector2 start=c-dir*length*k*(.54f*speed+.17f);
            Vector2 mid=c+dir*length*k*(1-speed)*.96f;
            Vector2 end=c+dir*length*k*(1.52f-.44f*speed);
            Vector2 width=dir.Orthogonal()*length*(.019f+.086f*speed)*k;
            if(!bright)
            {
                DrawColoredPolygon([start,mid+width,end,mid-width],Fade(tint,alpha*speed));
                return;
            }
            Line(start,end,Fade(pale,alpha*speed),Min(3.43f,width.Length()*.83f+.5f));
        }
        Stroke(axis,1,false);Stroke(axis.Orthogonal(),.58f,false);Stroke(axis,1,true);
        Stroke(axis.Orthogonal(),.58f,true);
        if(force>.28f && age<8)
        {
            var line=axis.Rotated(.84f);
            Line(c-line*z*.25f,c+line*length*.68f,Fade(white,alpha*speed),2.1f*speed);
        }
    }
}
