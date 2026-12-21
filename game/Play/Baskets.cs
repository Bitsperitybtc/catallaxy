using System;
using Godot;
using static Catallaxy.Geometry;
using static System.MathF;
namespace Catallaxy.Play;

internal sealed partial class Joinery
{
    void Basket(Vector3 p,float w,float h)
    {
        float r=.5f*w;
        for(int i=0;i<5;i++)
        {
            float u=i*.2f;
            var q=p+P(0,h*u,0);
            float a=r*(.712f+.277f*u);
            g.Pole(q,q+P(0,h*.191f,0),a,a+r*.071f,Tint(weave,.84f+.146f*(i%2)),11);
        }
        Band(p+P(0,h-.039f,0),r+.028f,.073f,pine,12);
        Band(p+P(0,h+.033f,0),r*.916f,.016f,walnut,12);
        for(int i=0;i<11;i++)
        {
            float a=i*Tau/11;
            var side=P(Sin(a),0,Cos(a));
            Line(p+side*r*.71f,p+side*r+P(0,h,0),.018f,Tint(oak,i%2==0?.868f:1.324f),4);
        }
    }

    void Apples(Vector3 p,float w,float h,Color shade)
    {
        Basket(p,w,h);
        Vector3 main=p+P(0,h+.058f,0);
        for(int i=0;i<10;i++)
        {
            float a=i*Tau*.189f;
            float y=i<6?0:i<9?.148f:.244f;
            float d=i<6?w*.337f:i<9?w*.193f:0;
            var at=main+P(Cos(a)*d,y,Sin(a)*d);
            float r=w*R(.144f,.193f);
            g.Ball(at,P(r,r*1.12f,r),Tint(shade,R(.87f,1.176f)),7,4);
            var stem=at+P(0,r,0);
            Line(stem,stem+P(.019f,.062f,0),.014f,shaft,3);
            var tilt=(i%2*2-1)*r;
            Leaf(stem,stem+P(tilt,.074f,0),.049f,leaves);
            g.Ball(at+P(-r*.53f,r*.54f,r*.546f),P(.018f,.014f,.02f),silk,4,3);
        }
    }

    void FruitCart()
    {
        // Red fruit, fresh bread and fire pears by the mill.
        var red=Paint("c74136",.273f);
        var pear=Paint("eba13c",.273f);
        Apples(P(-1.178f,.967f,.714f),.61f,.211f,pear);
        Apples(P(-.503f,.961f,.656f),.639f,.298f,red);
        Apples(P(.211f,1.007f,.642f),.567f,.199f,Paint("9cc45f",.241f));
        Barrel(P(-2.141f,.018f,-.176f),.336f,.92f);
        Apples(P(-2.125f,.927f,-.176f),.498f,.134f,red);
        Apples(P(-1.892f,.016f,.718f),.753f,.492f,pear);
        Apples(P(-1.166f,.014f,1.319f),.598f,.272f,red);
        var spot=P(1.034f,1.017f,.714f);
        Basket(spot,.713f,.207f);
        for(int i=0;i<6;i++)
        {
            var a=spot+P(.176f*(i%3-1),.101f,(i/3-.5f)*.2f);
            var tip=a+P((i%3-1)*.142f,.646f+R(-.12f,.1f),-.171f+i/3*.226f);
            var crust=Tint(Paint("cc8044",.88f),R(.868f,1.12f));
            var top=a.Lerp(tip,.8f);
            g.Pole(a,top,.076f,.114f,crust,7);
            g.Ball(top+P(0,.044f,.004f),P(.114f,.126f,.113f),crust,7,5);
            for(int j=0;j<3;j++)
            {
                var score=a.Lerp(tip,.392f+j*.159f);
                Line(score+P(-.059f,-.034f,.069f),score+P(.064f,.028f,.098f),.014f,straw,4);
            }
        }
        int jugs=4;
        for(int i=0;i<jugs;i++)Jug(P(-1.16f+i*.479f,1.409f,-.214f),.147f,.361f,i%2==0?russet:weave);
        Tumble(P(.653f,1.09f,1.006f),4);
        Tumble(P(-.221f,1.018f,1.014f),3);
        SunSign(P(1.574f,1.799f,.471f),.239f,red);
    }

    void Jug(Vector3 p,float r,float h,Color glaze)
    {
        Span<float> y=stackalloc float[]{0,.17f,.49f,.671f,.761f,.892f,.949f,1f};
        Span<float> k=stackalloc float[]{.63f,.903f,1,.97f,.38f,.34f,.451f,.447f};
        for(int i=1;i<y.Length;i++)
        {
            var c=i==3?silk:i==6?brass:glaze;
            g.Pole(p+P(0,h*y[i-1],0),p+P(0,h*y[i],0),r*k[i-1],r*k[i],c,9);
        }
        Band(p+P(0,h,0),r*.315f,.017f,umber,8);
        var from=p+P(r*.73f,h*.31f,-r*.297f);
        var top=from+P(r*.61f,.251f*h,0);
        Line(from,top,.023f,glaze);
        Line(top,p+P(0,h*.81f,0),.019f,glaze);
        var dot=p+P(0,h*.531f,r);
        Nail(dot,.04f,glaze);
        Nail(p+P(-r*.556f,h*.176f,r*.706f),r*.111f,silk);
    }

    void Bouquet(Vector3 p,float r,float h,int tone)
    {
        var a=p+P(0,h*.838f,0);
        for(int i=0;i<19;i++)
        {
            float angle=i*2.381f;
            var d=P(Cos(angle),0,Sin(angle));
            var end=a+r*(d*R(.372f,1.399f)+Vector3.Up*R(1.024f,2.351f));
            Line(a,end,.0093f,fern,3);
            Leaf(a.Lerp(end,.42f),end+d*.143f,R(.044f,.103f),i%2==0?leaves:fern);
            if(i%3==1)continue;
            Blossom(end,R(.07f,.127f),petals[(i%5==1?4:tone+i%2)%6]);
        }
    }
    void Flowers()
    {
        var indigo=Paint("50458e",.879f);
        var malachite=Paint("1f7464",.867f);
        Jug(P(1.933f,0,.574f),.403f,.986f,malachite);
        Bouquet(P(1.933f,0,.574f),.34f,.986f,0);
        Jug(P(1.611f,0,1.213f),.261f,.601f,russet);
        Bouquet(P(1.611f,0,1.213f),.269f,.601f,4);
        Jug(P(1.055f,0,1.386f),.296f,.757f,indigo);
        Bouquet(P(1.055f,0,1.386f),.251f,.757f,2);
        // Glazes repeat on the high shelf and on the wrapped counter.
        for(int i=0;i<8;i++)
        {
            var c=i%3==0?indigo:i%3==1?malachite:russet;
            var p=P(-1.286f+i*.349f,1.376f,-.183f);
            float h=R(.273f,.594f);
            Jug(p,.146f,h,c);
        }
        for(int i=0;i<6;i++)
        {
            var p=P(-1.262f+i*.477f,1.006f,.627f);
            var c=i%2==0?indigo:malachite;
            float h=R(.27f,.557f);
            if(i==1 || i==4)
            {
                Basket(p,.381f,h);
                Bouquet(p,.238f,h,i==1?2:0);
            }
            else Jug(p,.213f,h,c);
        }
        var tray=P(-1.589f,0,1.148f);
        Basket(tray,.696f,.447f);
        Bouquet(tray,.322f,.447f,1);
        for(int i=0;i<7;i++)
        {
            var a=P(-1.243f+i*.399f,1.049f,1.016f);
            Tumble(a,i is 2 or 5?5:2,.016f*Sin(i));
        }
        SunSign(P(-1.541f,1.731f,.411f),.268f,malachite);
    }

    void SunSign(Vector3 p,float r,Color centre)
    {
        Line(p,p+P(0,.527f,0),.018f,walnut);
        g.Pole(p-P(0,0,.069f),p,r*1.16f,r*1.151f,walnut,12);
        g.Pole(p,p+P(0,0,.033f),r*1.098f,r*1.044f,brass,12);
        g.Pole(p+P(0,0,.035f),p+P(0,0,.047f),r*.937f,r*.961f,centre,12);
        Blossom(p+P(0,0,.093f),r*.86f,silk);
    }
}
