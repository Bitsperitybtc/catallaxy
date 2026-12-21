using Godot;
using System;
using static Catallaxy.Geometry;
using static System.MathF;
namespace Catallaxy.Play;
internal sealed partial class Joinery
{
    static readonly Color[] petals=[
        Paint("fff1b7",.264f),Paint("fb5268",.264f),Paint("ba66c7",.264f),
        Paint("f29a32",.264f),Paint("ffe5de",.264f),Paint("e94872",.264f)
    ];
    void Leaf(Vector3 origin,Vector3 tip,float size,Color tone)
    {
        Vector3 m=(tip+origin)*.5f;
        Vector3 across=(tip-origin).Cross(P(.1f,.8f,1)).Normalized()*size;
        var ridge=m+Vector3.Back*size*.43f;
        var normal=Vector3.Back+Vector3.Up;
        g.Tri(origin,m+across,ridge,tone,normal);
        g.Tri(ridge,m+across,tip,Tint(tone,1.08f),normal);
        g.Tri(origin,ridge,m-across,Tint(tone,.71f),normal);
        g.Tri(ridge,m-across,tip,tone,normal);
    }
    void Blossom(Vector3 core,float radius,Color tone)
    {
        Vector3 u=Vector3.Right*radius,v=P(0,.82f,-.572f)*radius;
        var outward=P(0,.64f,.9f);
        float start=R(-PI,PI);
        for(int i=0;i<5;i++)
        {
            float a=start+i*Tau*.2f;
            Vector3 petal=(u*Cos(a)+v*Sin(a));
            Vector3 tangent=(-u*Sin(a)+v*Cos(a))*.49f;
            Vector3 p=core+petal*.727f,q=core+petal+outward*radius*.117f;
            g.Quad(core,p+tangent,q,p-tangent,Tint(tone,R(.83f,1.12f)),outward);
        }
        var top=core+.17f*radius*outward;
        g.Quad(top-u*.29f,top+v*.29f,top+u*.29f,top-v*.29f,straw,outward);
    }
    void Tumble(Vector3 point,int count,float slope=0)
    {
        int palette=(2+(int)kind)%5;
        var p=point;
        for(int j=0;j<count;j++)
        {
            var next=p+P(slope+R(-.063f,.063f),-R(.081f,.188f),R(-.014f,.034f));
            Line(p,next,.013f,fern,4);
            for(int i=0;i<5;i++)
            {
                float side=i%2==1?-1:1;
                Vector3 stem=p+P(side*R(.023f,.082f),R(-.072f,.071f),.01f);
                Leaf(stem,stem+P(side*R(.038f,.151f),R(-.188f,.105f),R(.087f,.142f)),
                    R(.052f,.109f),i==1?leaves:Tint(fern,R(.744f,1.327f)));
            }
            if(j%3==0)Blossom(next+P(.044f,-.021f,.118f),R(.051f,.087f),petals[palette]);
            p=next;
        }
    }
    void WindowBox(Vector3 p,float w)
    {
        var trough=p-Vector3.Up*.093f;
        g.Box(trough,P(w,.212f,.344f),walnut);
        g.Box(p+P(0,.011f,0),P(w+.031f,.058f,.393f),cedar);
        g.Box(p+P(0,-.179f,.048f),P(w+.026f,.055f,.302f),oak);
        for(int i=-1;i<=1;i++)
        {
            var at=trough+P(.387f*w*i,-.041f,.163f);
            g.Box(at,P(.065f,.24f,.069f),slate);
            Nail(at+P(0,.016f,.038f),.026f);
        }
        int tone=kind switch{House.Guild=>0,House.Herbalist=>2,House.Lodge=>3,House.Mill=>4,_=>1};
        int count=(int)(w*11);
        for(int j=0;j<count;j++)
        {
            float u=(j+.5f)/count-.5f;
            var at=p+P(u*w,.081f*Cos(13*u),R(-.124f,.118f));
            for(int i=0;i<6;i++)Leaf(at,at+P(R(-.11f,.175f),R(-.17f,.27f),R(.08f,.23f)),R(.054f,.123f),
                i==0?sprout:i%2==0?leaves:fern);
            for(int i=0;i<3;i++)
            {
                var spawn=at+P(R(-.066f,.062f),R(.016f,.243f),R(.013f,.18f));
                Leaf(at,spawn,.026f,leaves);
                Blossom(spawn,R(.047f,.104f),petals[i==1?4:tone]);
            }
        }
        Tumble(p+P(.39f*w,.072f,.177f),3);
    }

    void Barrel(Vector3 anchor,float r,float h)
    {
        int n=12;
        Vector3 Stave(float k,int i)
        {
            float a=Tau*i/n;
            return anchor+P(Sin(a)*r*(.881f+.119f*Sin(k*PI)),k*h,Cos(a)*r*(.881f+.119f*Sin(k*PI)));
        }
        for(int i=0;i<n;i++)
        {
            var c=Tint(cedar,R(.77f,1.177f));
            for(int j=0;j<4;j++)
            {
                float a=j*.25f,b=a+.25f;
                g.Quad(Stave(a,i),Stave(a,i+1),Stave(b,i+1),Stave(b,i),c,Stave(a,i)-anchor-Vector3.Up*(h*a));
            }
        }
        foreach(float t in new[]{.056f,.259f,.743f,.926f})
        {
            float size=r*(.938f+.117f*Sin(t*PI));
            Band(anchor+Vector3.Up*t*h,size,h*.053f,ash,n);
            Band(anchor+Vector3.Up*(t+.044f)*h,size+.003f,h*.014f,slate,n);
        }
        Band(anchor+Vector3.Up*.981f*h,.899f*r,h*.017f,oak,n);
        for(int j=-2;j<=2;j++)
        {
            float x=j*r*.309f;
            float d=Sqrt(.761f*r*r-x*x);
            Line(anchor+P(x,h,d),anchor+P(x,h,-d),.008f,shaft,4);
        }
        Nail(anchor+P(.354f*r,h,.3f*r),r*.104f,walnut);
    }

    void LightBox(Vector3 p,float s)
    {
        g.Box(p,P(.244f,.319f,.208f)*s,lamp);
        foreach(int sign in new[]{-1,1})
        {
            g.Box(p+P(0,sign*.166f,0)*s,P(.287f,.056f,.267f)*s,walnut);
            g.Box(p+P(sign*.113f,0,.097f)*s,P(.034f,.32f,.048f)*s,shaft);
            g.Box(p+P(0,.105f*sign,.109f)*s,P(.224f,.024f,.024f)*s,brass);
        }
        g.Pole(p+P(0,.193f,0)*s,p+P(0,.329f,0)*s,.244f*s,.015f*s,fascia,4);
        Nail(p+P(0,.343f,0)*s,.042f*s,brass);
        var bottom=p-P(0,.237f,0)*s;
        Nail(bottom,.058f*s);
        Line(bottom,bottom-P(0,.154f,0)*s,.034f*s,wine,5);
    }
    void Chimney(float x,float z,float y,int courses)
    {
        var p=P(x,y,z);
        g.Box(p+P(0,courses*.086f,0),P(.631f,.175f*courses,.557f),ash);
        for(int i=0;i<courses;i++)
        {
            var q=p+Vector3.Up*(.089f+.174f*i);
            var col=Tint(i%3==0?brick:lintel,R(.681f,.94f));
            g.Box(q,P(.654f,.158f,.581f),col);
            float dx=i%2==0?-.097f:.129f;
            g.Box(q+P(dx,0,.283f),P(.026f,.164f,.032f),ash);
            if(i%3==0)g.Box(q+P(.328f,0,-.06f),P(.03f,.157f,.069f),ash);
        }
        var top=p+P(0,.174f*courses,0);
        g.Box(top,P(.769f,.113f,.694f),walnut);
        g.Box(top+P(0,.084f,0),P(.819f,.116f,.736f),brick);
        g.Box(top+P(0,.149f,0),P(.545f,.045f,.482f),black);
        foreach(int i in new[]{-1,1})
        {
            var flue=top+P(i*.163f,.149f,0);
            g.Pole(flue,flue+Vector3.Up*.35f,.159f,.109f,shingle,8);
            Band(flue+Vector3.Up*.283f,.147f,.069f,walnut,8);
            Band(flue+Vector3.Up*.355f,.105f,.006f,black,8);
        }
    }
}
