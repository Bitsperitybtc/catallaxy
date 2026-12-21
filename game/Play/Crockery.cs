using System;
using Godot;
using static Catallaxy.Geometry;
using static System.MathF;
namespace Catallaxy.Play;

internal sealed partial class Joinery
{
    void Supper(Vector3 a)
    {
        var top=Table(a-P(.107f,0,0),.764f,1.411f,.523f);
        var cloth=top+P(.093f,.016f,.103f);
        g.Box(cloth,P(.595f,.019f,1.043f),cranberry);
        for(int s=-1;s<=1;s+=2)
        {
            var edge=cloth+P(s*.24f,0,0);
            g.Box(edge+Vector3.Up*.011f,P(.031f,.009f,1.008f),silk);
            g.Box(cloth+P(0,.011f,s*.478f),P(.494f,.009f,.041f),brass);
            for(int i=-3;i<=3;i++)
                g.Box(edge+P(-.04f*s,.011f,.112f*i),P(.036f,.009f,.036f),brass,PI/4);
            var bowl=cloth+P(-.064f,.023f,.276f*s);
            Bowl(bowl,.173f,true,skyBlue);
            Line(bowl+P(.221f,.01f,.14f),bowl+P(.221f,.01f,-.076f),.016f,brass);
            g.Ball(bowl+P(.221f,.017f,-.092f),P(.039f,.021f,.064f),brass);
        }
        Jug(top+P(-.193f,0,-.511f),.117f,.334f,turquoise);
        Loaf(top+P(.145f,.061f,-.511f),.143f);
        Loaf(top+P(-.182f,.087f,.079f),.114f);
        var bench=a+P(.386f,0,.03f);
        g.Box(bench+P(0,.271f,0),P(.307f,.126f,1.326f),cedar);
        g.Box(bench+P(0,.324f,0),P(.329f,.037f,1.341f),pine);
        for(int i=-1;i<=1;i+=2)
        {
            g.Box(bench+P(0,.157f,i*.551f),P(.216f,.321f,.134f),walnut);
            g.Box(bench+P(0,.349f,i*.551f),P(.331f,.016f,.031f),slate);
        }
    }
    void Draught(Vector3 at)
    {
        Barrel(at+P(.102f,0,-.274f),.303f,.671f);
        Barrel(at+P(-.086f,0,.212f),.263f,.431f);
        var tray=at+P(.104f,.676f,-.263f);
        Jug(tray,.116f,.357f,fern);
        Jug(tray+P(.071f,0,.196f),.086f,.22f,brickred);
        var keg=at+P(-.073f,.436f,.212f);
        for(int j=0;j<3;j++)
        {
            float t=Tau*j/3;
            var mug=keg+P(Cos(t),0,Sin(t))*.121f;
            Band(mug,.077f,.153f,cedar);
            Band(mug+Vector3.Up*.137f,.079f,.033f,brass);
            Band(mug+Vector3.Up*.169f,.065f,.009f,Mark(straw,.217f));
            Nail(mug+P(.071f,.1f,0),.041f,shaft);
        }
    }

    static readonly Color skyBlue=Paint("3085ad",.236f);
    void PottersWheel(Vector3 at)
    {
        Band(at,.53f,.077f,walnut,12);
        Band(at+P(0,.079f,0),.481f,.09f,cedar,12);
        Band(at+P(0,.148f,0),.437f,.053f,oak,12);
        Band(at+P(0,.191f,0),.112f,.294f,shaft);
        for(int i=0;i<8;i++)
        {
            var q=at+P(Sin(i*PI/4),0,Cos(i*PI/4))*.416f;
            Beam(at+P(0,.35f,0),q+P(0,.184f,0),.074f,cedar);
            Nail(q+P(0,.191f,0),.032f,brass);
        }
        Band(at+P(0,.427f,0),.392f,.072f,walnut,16);
        Band(at+P(0,.491f,0),.376f,.067f,brick,16);
        Band(at+P(0,.55f,0),.382f,.016f,brass,16);
        Jug(at+P(0,.569f,0),.171f,.329f,brickred);
        for(int j=0;j<6;j++)
        {
            var p=at+P(.317f,.074f,.266f);
            g.Box(p+P(.081f*(j%3),0,j*.029f),P(.072f,.036f,.053f),j%2==0?cream:cobalt,.69f*j);
        }
    }

    void Ceramics(Vector3 a,float w,float d)
    {
        var top=Table(a,w,d,.638f);
        g.Box(top+P(0,.025f,0),P(w-.054f,.041f,d-.071f),blueTile);
        for(int i=-1;i<=1;i++)
        {
            var p=top+P(i*.537f,.047f,-.016f);
            WallPlate(p+P(0,.31f,-.174f),.245f-Abs(i)*.041f,i==0?cobalt:turquoise);
            for(int j=0;j<3;j++)
            {
                var q=p+P(0,j*.052f,.066f);
                Bowl(q,.186f,false,j%2==0?china:cobalt);
            }
        }
        var tray=top+P(.053f,.864f,-.197f);
        g.Box(tray,P(1.634f,.067f,.218f),cedar);
        foreach(int s in new[]{-1,1})
        {
            Beam(tray+P(.693f*s,-.035f,.101f),tray+P(.693f*s,-.27f,-.13f),.061f,walnut);
            Jug(tray+P(.563f*s,.049f,0),.114f,.296f,cobalt);
            Jug(tray+P(.354f*s,.043f,0),.079f,.196f,china);
        }
        // Split shells. The constellation on each claw has the same
        // gap as the marks on the clay crab's porcelain armour.
        for(int j=-1;j<=1;j++)
        {
            var p=tray+P(j*.165f,.049f,.041f);
            for(int i=0;i<5;i++)
            {
                float t=PI*i/4;
                var dir=P(.083f*Cos(t),.082f*Sin(t),.013f);
                g.Box(p+dir,P(.042f,.052f,.123f),i==2?cobalt:china,0,t);
                Nail(p+dir+P(0,0,.065f),.014f,i==2?straw:cobalt);
            }
        }
    }
}
