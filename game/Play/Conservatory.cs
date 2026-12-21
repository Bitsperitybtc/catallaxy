using System;
using Godot;
using static Catallaxy.Geometry;
using static System.MathF;
namespace Catallaxy.Play;
internal sealed partial class Joinery
{
    static readonly Color malachite=Paint("1f7464",.867f);
    void HerbTray(Vector3 a,float w,float d)
    {
        var top=Table(a,w,d,.469f);
        g.Box(top,P(w,.137f,d),shaft);
        g.Box(top+P(0,.067f,0),P(w-.083f,.028f,d-.108f),umberShadow);
        foreach(int s in new[]{-1,1})
        {
            g.Box(top+P(s*(w-.027f)/2,.087f,0),P(.044f,.058f,d),pine);
            g.Box(top+P(0,.074f,s*(d-.032f)/2),P(w,.063f,.055f),oak);
        }
        for(int i=0;i<8;i++)
        {
            var c=top+P(R(.04f,.241f),.104f,(i-3.5f)*d/8);
            float h=R(.13f,.61f);
            var head=c+P(-.036f,h,.084f);
            Line(c,head,.009f,leaves,4);
            for(int j=0;j<7;j++)
            {
                float t=Tau*j/7;
                var q=c.Lerp(head,j*.113f);
                Leaf(q,q+P(.21f*Cos(t),.096f,.197f*Sin(t)),.089f,j%2==0?leaves:fern);
            }
            Blossom(head,.131f,petals[i%petals.Length]);
            var herb=c-P(.349f,0,0);
            for(int j=0;j<6;j++)
            {
                float t=2.4f*j;
                Leaf(herb,herb+P(.166f*Sin(t),.183f+.117f*Cos(t),.174f*Cos(t)),.066f,j%2==0?sprout:fern);
            }
        }
        // Three suspended seed baskets on a common lath.
        var beam=top+P(.251f,1.381f,-.574f);
        g.Box(beam,P(.099f,.097f,1.446f),walnut);
        Beam(beam-P(0,0,.711f),beam-P(0,1.374f,.693f),.083f,shaft);
        Beam(beam+P(0,0,.523f),beam+P(.104f,-.399f,.298f),.076f,cedar);
        for(int i=0;i<3;i++)
        {
            var peg=beam+P(0,.044f,.589f*(i-1));
            var basket=peg-P(.063f,i%2==0?.536f:.441f,.011f);
            Basket(basket,.389f,.139f);
            for(int j=-1;j<2;j+=2)Line(basket+P(.16f*j,.138f,0),peg,.012f,brass);
            Blossom(basket+P(0,.187f,0),.209f,petals[2+i]);
            Tumble(basket+P(-.119f,.133f,.132f),4,-.048f);
        }
    }

    void Retort(Vector3 a,float w,float d)
    {
        var top=Table(a,w,d,.57f);
        var heat=top+P(-.177f,0,-.179f);
        Band(heat,.211f,.131f,slate);
        Band(heat+P(0,.133f,0),.147f,.079f,honey);
        var pot=heat+P(0,.344f,0);
        g.Ball(pot,P(.213f,.216f,.203f),turquoise,13,7);
        Band(pot+P(0,.116f,0),.19f,.063f,brass);
        g.Pole(pot+P(0,.148f,0),pot+P(0,.33f,0),.137f,.079f,malachite,10);
        Band(pot+P(0,.294f,0),.103f,.072f,brass);
        for(int i=0;i<9;i++)
        {
            var q=pot+P(.111f*Sin(i*2.399f),.051f*Sin(i),.169f);
            Nail(q,R(.009f,.026f),silk);
        }
        var beak=pot+P(.41f,.447f,.013f);
        Line(pot+P(0,.331f,0),pot+P(.094f,.482f,0),.046f,brass,8);
        Line(pot+P(.073f,.459f,0),beak,.044f,brass);
        Line(beak,beak-P(0,.235f,0),.033f,brass);
        Vector3 Coil(int i)=>beak+P(.117f*Cos(i*PI*.2f),-.122f-i*.009f,.118f*Sin(i*PI*.2f));
        for(int i=0;i<36;i++)Line(Coil(i),Coil(i+1),.018f,brass);
        Jug(top+P(.223f,.019f,-.172f),.138f,.298f,cobalt);
        for(int i=0;i<4;i++)
        {
            var bottle=top+P(-.315f+i*.192f,.018f,.207f);
            float h=R(.241f,.361f);
            Color tint=i%2==1?malachite:cranberry;
            Band(bottle,.071f,h*.537f,tint,10);
            g.Pole(bottle+P(0,h*.53f,0),bottle+P(0,h*.683f,0),.071f,.031f,tint,10);
            Band(bottle+P(0,h*.667f,0),.031f,h*.167f,silver,10);
            Band(bottle+P(0,h*.784f,0),.045f,.052f,pine);
            Nail(bottle+P(.029f,h*.413f,.054f),.017f,cream);
        }
    }
    void WindowGarden(Vector3 a,float w,float d)
    {
        var top=Table(a,w,d,.611f);
        for(int i=0;i<6;i++)
        {
            var p=top+P((i-2.5f)*.397f,0,.018f);
            float r=.172f;
            g.Pole(p,p+P(0,.192f,0),.123f,r,i%2==0?brickred:cobalt,11);
            Band(p+P(0,.153f,0),.189f,.054f,i%2==0?oak:cream);
            Band(p+P(0,.196f,0),.159f,.016f,walnut);
            for(int j=0;j<8;j++)
            {
                var t=j*2.391f;
                var q=p+P(0,.184f,0);
                Leaf(q,q+P(.232f*Cos(t),R(.087f,.344f),.19f*Sin(t)),.081f,j%2==0?fern:leaves);
            }
            Blossom(p+P(0,.391f,0),.145f,petals[i]);
        }
        for(int s=-1;s<2;s+=2)
        {
            for(int i=0;i<4;i++)Tumble(P(s*(1.847f-i*.302f),2.121f,-1.408f),i==0?8:3,-.03f*s);
            Tumble(P(s*1.942f,1.89f,-1.173f),7,-s*.011f);
        }
    }
}
