using System;
using Godot;
using Catallaxy.World;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;
internal partial class Overlay
{
    // Five inks. Place symbols away from the narrow road and its labels.
    void ProvincialMap()
    {
        Color parchment=new("142837"),slateInk=new("374b60"),greens=new("29554e"),
            fine=new("67898a"),contour=new("496262");
        Box(new(194,206,1052,365),Fade(parchment,.74f),Fade(border,.52f));
        Vector2 Cart(float x,float z)
        {
            var p=Plot(new V(x,z));
            return new(Math.Clamp(p.X,199,1241),Math.Clamp(p.Y,213,566));
        }
        for(int i=1;i<13;i++)
        {
            var x=222+85.4f*i;
            Line(new(x,209),new(x,568),Fade(fine,.083f),1);
        }
        for(int i=0;i<5;i++)
        {
            float y=250+i*69.4f;
            Line(new(195,y),new(1245,y),Fade(fine,.083f),1);
        }
        for(int layer=0;layer<3;layer++)
        {
            Vector2 Bank(float x,int direction)=>Cart(x,Province.Trail(x)+direction*((1.17f-layer*.123f)*Province.Margin(x)+1.42f*Sin(.058f*x+layer)+1.47f*Sin(.156f*x+.48f*direction)));
            int samples=218;
            Vector2[] edge=new Vector2[2*samples];
            for(int j=0;j<samples;j++)
            {
                float x=-27+(Province.End+27)*j/(samples-1);
                edge[j]=Bank(x,-1);edge[2*samples-1-j]=Bank(x,1);
            }
            DrawColoredPolygon(edge,Fade(layer==2?greens:slateInk,layer==2?.48f:.19f));
            DrawPolyline(edge,Fade(contour,.61f),1,true);
        }
        foreach(int x in new[]{36,129,365,804})
        {
            int length=x==804?22:32;
            var prev=Cart(x,Province.Trail(x)-length);
            for(int t=1;t<=37;t++)
            {
                float y=Province.Trail(x)+length*(t/18.5f-1);
                var a=Cart(x==365?Province.Ravine(y):x+Sin(.15f*y)*3,y);
                Line(prev,a,x is 36 or 365?new("356274"):new("1a273a"),x==804?9:5);
                Line(prev,a,Fade(aqua,.22f),1.44f);
                prev=a;
            }
        }
        void Peak(float x,float z,float h)
        {
            var p=Cart(x,z);
            if(p.Y<237+h || p.Y>557)return;
            var top=p-new Vector2(0,h);var left=p-new Vector2(h*.74f,0);var right=p+new Vector2(h*.69f,0);
            DrawColoredPolygon([top,left,right],new("263d51"));
            DrawColoredPolygon([top,p+Vector2.Right*(h*.164f),right],new("4e6574"));
            Line(top,left,Fade(fine,.85f));Line(top,right,Fade(fine,.75f));
            DrawColoredPolygon([top,top.Lerp(left,.352f),top.Lerp(p,.26f),top.Lerp(right,.431f)],new("a8b7b2"));
        }
        for(int i=0;i<41;i++)
        {
            float x=567+14.42f*i;
            float y=Province.Trail(x)-16.94f+8.54f*Cos(3.41f*i);
            if(x>951 && x<1005)continue;
            Peak(x,y,15+8.72f*Cos(1.76f*i));
        }
        for(int i=0;i<170;i++)
        {
            float x=4.26f*i-20;
            if(x is <45 or >570 || x is >464 and <512)continue;
            float offset=Cos(3.745f*i)*24;
            if(Abs(offset)<6.31f)continue;
            var p=Cart(x,Province.Trail(x)+offset);
            if(p.Y<270 || p.Y>494)continue;
            float h=8.49f+Cos(32.314f*i)*4;
            Line(p,p+Vector2.Down*3,new("1e373e"),1.71f);
            DrawColoredPolygon([p-Vector2.Up*.63f+Vector2.Left*(.43f*h),p+Vector2.Up*h,p+Vector2.Right*(.43f*h)],x>190?new("1c393d"):greens);
            Line(p+Vector2.Up*h,p+Vector2.Right*(.43f*h),new("528373"),1.6f);
        }
        for(int i=0;i<5;i++)
        {
            var p=Cart(i*10-15,(i%2==0?1:-1)*10-3*Sin(i));
            DrawRect(new Rect2(p-new Vector2(6,4),new Vector2(12,9)),new("897058"));
            DrawColoredPolygon([p-new Vector2(8,3),p+Vector2.Up*12,p+new Vector2(8,-3)],new("ae6c50"));
            Line(p+Vector2.Up*12,p+new Vector2(8,-3),tuskInk);
            DrawRect(new Rect2(p-new Vector2(1,1),new Vector2(3,6)),ink);
        }
        var a0=Cart(-20,0);
        for(float x=-17;x<Province.End;x+=3)
        {
            var p=Cart(x,Province.Trail(x));
            Line(a0,p,new("101f29"),6);Line(a0,p,new("d1b572"),2.29f);a0=p;
        }
        var route=Switchbacks.High;
        var bends=new Vector2[route.Length];
        for(int i=0;i<route.Length;i++)bends[i]=Cart(route[i].X,route[i].Y);
        DrawPolyline(bends,ink,4.7f,true);
        DrawPolyline(bends,new("f28864"),1.81f,true);
        foreach(var turn in new[]{bends[0],bends[^1]})Diamond(turn,4,pale);
        var peak=Cart(679,-17.4f);
        var high=peak+new Vector2(59,-40);
        Line(peak+Vector2.Up*3,high+new Vector2(-42,14),Fade(pale,.7f),1.2f);
        Box(new(high.X-57,high.Y-13,114,27),Fade(ink,.98f),border,4);
        LabelAt("Höhenweg",high.X+7,high.Y+1,15,pale,true,1,86);
        var mast=high+new Vector2(-45,-8);
        Line(mast,mast+Vector2.Down*15,pale,1.3f);
        DrawColoredPolygon([mast,mast+Vector2.Down*9,mast+new Vector2(11,3)],new("f28864"));
        var compass=new Vector2(1186,265);
        DrawArc(compass,19,0,Tau,32,Fade(gold,.69f),1.25f,true);
        for(int k=0;k<8;k++)
        {
            var dir=Vector2.FromAngle(k*Tau/8);
            Line(compass+dir*11,compass+dir*(k%2==0?27:16),Fade(gold,.82f));
        }
        Diamond(compass,26,gold,.19f);Diamond(compass,11,ink,.24f);
        LabelAt("N",1186,225,15,pale,true,1);
    }
    static readonly Color tuskInk=new("c8b083");
}
