using System;
using Godot;
using static Catallaxy.Geometry;
using static System.MathF;
namespace Catallaxy.Play;

internal sealed partial class Joinery
{
    void Bunk(Vector3 a,float w,float d)
    {
        g.Box(a+P(0,.242f,0),P(w,.266f,d),walnut);
        g.Box(a+P(0,.347f,0),P(w+.017f,.081f,d+.036f),oak);
        g.Box(a+P(0,.426f,0),P(w-.021f,.086f,d),parchment);
        foreach(int s in new[]{-1,1})
        foreach(int t in new[]{-1,1})
        {
            var post=a+P((w*.5f-.031f)*s,0,(d*.5f-.031f)*t);
            float h=t==1?.558f:.801f;
            Band(post,.059f,h,cedar,6);
            Band(post+P(0,h-.025f,0),.071f,.054f,brass,6);
            Nail(post+P(0,h+.053f,0),.068f,oak);
        }
        var pillow=a+P(0,.516f,-.864f);
        g.Ball(pillow,P(.363f,.133f,.296f),cream,12,6);
        for(int i=-1;i<=1;i+=2)
            Line(pillow+P(i*.286f,.046f,-.123f),pillow+P(i*.286f,.062f,.135f),.017f,lintel);
        // A rough checked wool blanket. The selvedge follows the edge
        // down either side of the mattress instead of floating above it.
        Vector3 Knit(int i,int j)
        {
            float x=i*w/14;
            float y=.513f+.017f*Cos(.97f*j+.21f*i)-.021f*Cos(.74f*i+.212f*j);
            if(Abs(i)==7)y-=.158f;
            if(Abs(i)==6)y-=.036f;
            return a+P(x,y,-.643f+j*.094f);
        }
        for(int j=0;j<18;j++)
        for(int i=-7;i<7;i++)
        {
            var tone=(i+8)%5==0?j%5==1?cream:leaves:j%5==1?turquoise:fern;
            if(j==0 || j==17)tone=wine;
            g.Quad(Knit(i,j),Knit(i+1,j),Knit(i+1,j+1),Knit(i,j+1),Tint(tone,R(.891f,1.016f)),Vector3.Up);
        }
        var bag=a+P(.07f,.573f,.74f);
        Line(bag-P(.319f,0,0),bag+P(.293f,0,0),.117f,lintel,10);
        foreach(int s in new[]{-1,1})
            Line(bag+P(.182f*s-.031f,0,0),bag+P(.182f*s+.036f,0,0),.129f,walnut,8);
        var skin=a+P(.404f,.724f,-.733f);
        Beam(skin,skin+P(.019f,.633f,0),.033f,cedar);
        g.Box(skin+P(-.036f,.361f,.066f),P(.128f,.511f,.141f),leaves);
    }

    void Rack(Vector3 a)
    {
        Barrel(a+P(.144f,0,.074f),.276f,.592f);
        var axe=a+P(-.13f,.043f,-.284f);
        Line(axe,axe+P(-.127f,.979f,-.023f),.049f,oak,7);
        g.Box(axe+P(.023f,.793f,-.032f),P(.385f,.183f,.131f),slate,0,-.17f);
        g.Box(axe+P(.211f,.744f,-.032f),P(.057f,.269f,.161f),silver,0,-.17f);
        var bundle=a+P(.054f,.634f,.149f);
        var fawn=Paint("c18751",.28f);
        for(int j=0;j<3;j++)
        {
            var q=bundle+P(j*.021f,j*.098f,j*-.017f);
            g.Box(q,P(.481f,.09f,.318f),j==2?fawn:j==1?fern:cream,j*.18f);
        }
        for(int i=0;i<9;i++)
            Nail(bundle+P(R(-.146f,.158f),.243f,R(-.127f,.087f)),.018f,silk);
    }

    void ForestHeater(Vector3 a)
    {
        var drum=a+P(-.144f,.137f,.027f);
        Band(drum,.351f,.652f,slate,10);
        foreach(float y in new[]{.035f,.461f,.654f})
            Band(drum+P(0,y,0),.379f,.062f,walnut);
        foreach(int i in new[]{-1,1})
        {
            Band(drum+P(.22f*i,-.118f,.137f),.076f,.161f,walnut,6);
            Line(drum+P(.112f*i,.232f,.307f),drum+P(.112f*i,.232f,.36f),.069f,honey,8);
        }
        var flue=drum+P(-.093f,.682f,-.131f);
        Band(flue,.122f,1.192f,ash,10);
        for(int i=0;i<4;i++)Band(flue+P(0,.301f*i,0),.151f,.061f,brass);
        Jug(drum+P(.141f,.721f,.113f),.142f,.322f,blueTile);
        for(int j=0;j<3;j++)
        for(int i=0;i<3-j;i++)
        {
            var p=a+P(.213f+.142f*i+.066f*j,.102f+j*.124f,0);
            Line(p-P(0,0,.234f),p+P(0,0,.254f),.081f,shaft,7);
            Line(p+P(0,0,.26f),p+P(0,0,.269f),.067f,pine,7);
        }

        // A pair of found antlers, the same sweep as the forest shrine.
        var centre=P(1.256f,1.349f,-1.335f);
        Line(centre-P(0,0,.19f),centre,.311f,walnut,8);
        Line(centre,centre+P(0,0,.039f),.268f,fern,8);
        g.Ball(centre+P(0,.05f,.091f),P(.101f,.154f,.127f),cream);
        foreach(int s in new[]{-1,1})
        {
            var p=centre+P(.065f*s,.101f,.169f);
            for(int j=0;j<5;j++)
            {
                var q=p+P(s*(.139f-j*.024f),.076f+j*.033f,.027f);
                g.Pole(p,q,.038f-j*.005f,.036f-j*.006f,lintel,6);
                if(j!=0)g.Pole(p,p+P(-.046f*s,.119f+j*.029f,.101f),.024f,.003f,silk,6);
                p=q;
            }
        }
        Tumble(P(1.941f,2.14f,-1.376f),8,-.012f);
    }
}
