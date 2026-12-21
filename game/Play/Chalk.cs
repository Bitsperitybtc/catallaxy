using System;
using Catallaxy.World;
using Godot;
using static Catallaxy.Geometry;
using static System.MathF;
namespace Catallaxy.Play;
internal sealed partial class Joinery
{
    internal void CascadeRock()
    {
        for(int i=-3;i<=3;i++)
        {
            float x=i*1.711f;
            float peak=R(5.43f,6.321f);
            Shelf(P(x,-.211f,-1.621f),1.761f,1.412f,peak,chalkBlue,salt,cap,(i+4)%3);
            Shelf(P(x*1.112f,-.243f,-4.024f),2.884f,3.719f,peak*1.35f,tracery,silt,cap,(i+5)%3);
            if(i==0 || i==1)continue;
            float edge=i==2?7.34f:i==-2?4.209f:2.63f;
            Shelf(P(x,-.176f,.212f),1.679f,1.254f,edge,chalkBlue,silt,cap,(i+5)%3);
            Shelf(P(x,-.111f,1.276f),1.43f,1.116f,edge*.629f,tracery,salt,leaves,(i+3)%3);
        }
        Shelf(P(-1.183f,-.236f,1.478f),2.271f,1.032f,1.689f,clayWhite,salt,cap,2);
        Shelf(P(2.346f,-.236f,1.762f),1.276f,.872f,2.573f,clayWhite,salt,cap,1);
        Shelf(P(-5.189f,-.236f,1.947f),1.32f,.871f,1.417f,tracery,silt,cap,1);
        for(int k=0;k<34;k++)
        {
            var p=P(R(-5.812f,6.1f),.046f,R(2.041f,2.969f));
            float r=R(.176f,.591f);
            g.Ball(p,P(r,.821f*r,.779f*r),Tint(salt,R(.88f,1.16f)),8,5);
            if(k%2==0)
            {
                for(int l=0;l<9;l++)
                {
                    var q=p+P(R(-.348f,.288f),.293f,R(.017f,.312f));
                    Leaf(q,q+P(R(-.561f,.319f),R(.19f,.831f),R(.121f,.412f)),R(.109f,.213f),l%2==0?sprout:cap);
                }
            }
        }
        // An older measuring stone still bears the flood height.
        var pos=P(-3.202f,3.153f,.802f);
        g.Box(pos,P(.68f,3.042f,.546f),inkBlue,0,-.139f);
        for(int j=0;j<12;j++)
        {
            var head=pos+P(.148f*(j-6)*.19f,(j-6)*.19f,.293f);
            g.Box(head,P(j%5==1?.621f:.323f,.066f,.049f),j==6?brass:chalkBlue,0,-.139f);
        }
        RiverKite(pos+P(.14f,1.881f,.298f),1.234f,.136f);
    }

    // Fractured, thick ceramic flumes. Build each half from broken rings
    // and retain a little cobalt slip on the inside of the tube.
    internal void ChinaSliver(Pitch w)
    {
        float r=.903f*w.Half.Y;
        float half=w.Half.X-.164f;
        int n=w.Variant==0?13:18;
        int m=16;
        float[] fracture=new float[n+1];
        for(int i=0;i<=n;i++)fracture[i]=R(.031f,.492f);
        Vector3 Pos(int i,int j,float depth=0)
        {
            float t=(float)j/m;
            float phase=(w.Variant==0?-.346f:-1.264f)+i*Tau/23+.167f*t;
            float cut=fracture[i]*(1-t)+fracture[n-i]*t;
            float x=(t*2-1)*(half-cut);
            return P(x,.122f+(r+depth)*Sin(phase)+.171f*t,(r+depth)*Cos(phase));
        }
        for(int i=0;i<n;i++)
        for(int j=0;j<m;j++)
        {
            bool lip=j==2 || j==12;
            bool line=j==4 || j==10;
            bool pebble=j==7 && (i+1)%3==0;
            float d=lip?.127f:line?.051f:.014f;
            var a=Pos(i,j,d);var b=Pos(i,j+1,d);var c=Pos(i+1,j+1,d);var e=Pos(i+1,j,d);
            var u=Pos(i,j,-.21f);var v=Pos(i,j+1,-.21f);var y=Pos(i+1,j+1,-.21f);var z=Pos(i+1,j,-.21f);
            var shade=pebble?brass:lip?blueTile:line?inlay:((j==6 || j==9) && i%4==0)?tin:clayWhite;
            if(w.Variant==1)shade=pebble?alabaster:lip?oldGold:line?chalkBlue:((j+i)%7==0)?tin:copperGreen;
            g.Quad(a,b,c,e,Tint(shade,R(.87f,1.069f)),a-u);
            g.Quad(u,v,y,z,Tint(inlay,R(.469f,.813f)),u-a);
            if(i==0)g.Quad(a,b,v,u,clayWhite,a-e);
            if(i+1==n)g.Quad(e,c,y,z,Tint(clayWhite,.877f),e-a);
            if(j==0 || lip || line)g.Quad(a,e,z,u,tracery,a-b);
            if(j+1==m || lip || line)g.Quad(b,c,y,v,tracery,b-a);
        }
        for(int i=0;i<36;i++)
        {
            var q=P(R(-half,half),R(-.003f,.083f),r*R(.681f,1.071f));
            float a=R(.138f,.377f);
            g.Box(q,P(1.13f*a,a*.324f,a),i%4==2?inlay:i%3==0?inkBlue:alabaster,R(-1.33f,1.131f),R(-.362f,.263f),R(-.341f,.618f));
            if(i%3==0)
                for(int j=0;j<6;j++)
                    Leaf(q,q+P(R(-.35f,.392f),R(.201f,.541f),R(.087f,.236f)),.133f,j%2==1?leaves:fern);
        }
        for(int i=0;i<4;i++)Tumble(Pos(5,9+i*2,.056f),i+4,-.01f);
    }
}
