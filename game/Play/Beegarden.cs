using System;
using Godot;
using static Catallaxy.Geometry;
using static System.MathF;

namespace Catallaxy.Play;
internal sealed partial class Joinery
{
    void Skep(Vector3 root,float size,int kindOf)
    {
        if(kindOf==2)
        {
            // The hives have been lashed to a low stool. Old plugs
            // in the straw show the size of the first owner's bees.
            Band(root,.573f*size,.117f*size,walnut,12);
            root+=Vector3.Up*size*.109f;
        }
        int bands=14;
        for(int j=0;j<bands;j++)
        {
            float t=j/(float)bands;
            float radius=.462f*Pow(1-t*t*t,.512f);
            var p=root+P(0,t*1.084f,0)*size;
            Band(p,radius*size,.089f*size,Tint(j%3==0?wheat:beeswax,R(.87f,1.103f)),15);
            Band(p,radius*size*1.034f,.028f*size,sienna,15);
            if(j==bands-1)g.Ball(p+Vector3.Up*.093f*size,P(.173f,.082f,.173f)*size,wheat);
        }
        for(int j=0;j<5;j++)
        {
            float t=(j+.46f)*Tau/5;
            Vector3 prev=root+P(Sin(t),0,Cos(t))*.466f*size;
            for(int i=1;i<=5;i++)
            {
                float v=i*.2f;
                float r=.481f*Pow(1-v*v*v,.481f)+.008f;
                var q=root+P(Sin(t)*r,1.168f*v,Cos(t)*r)*size;
                Line(prev,q,.026f*size,kindOf==1?wine:oak,5);
                prev=q;
            }
        }
        var entry=root+P(0,.29f,.449f)*size;
        Line(entry,entry+Vector3.Back*size*.05f,.117f*size,umber,11);
        g.Box(entry+P(0,-.116f,.134f)*size,P(.436f,.052f,.479f)*size,oak);
        Blossom(root+P(.037f,1.131f,.027f)*size,.131f*size,petals[kindOf]);
    }

    internal void BeeGarden(int variant)
    {
        // The beekeeper leaves a lane to collect comb behind the stands.
        var bench=P(0,.047f,-.21f);
        Table(bench,5.059f,1.176f,.612f);
        for(int i=-2;i<=2;i++)
        {
            float s=R(.844f,1.026f);
            var hive=bench+P(i*.992f,.612f,R(-.061f,.081f));
            Skep(hive,s,(i+2+variant)%3);
        }
        foreach(int s in new[]{-1,1})
        {
            var post=bench+P(2.427f*s,0,-.44f);
            Beam(post,post+Vector3.Up*2.613f,.241f,walnut);
            Beam(post+P(0,1.668f,0),post+P(0,2.351f,1.39f),.096f,cedar);
            Line(post+P(0,2.476f,0),post+P(0,2.389f,1.786f),.068f,pine);
            Lantern(post+P(0,1.878f,1.568f),.81f,variant==0?wine:turquoise);
        }
        if(variant==0)
        {
            Gable(P(0,2.624f,.086f),1.348f,2.823f,.798f,Paint("79723c",.888f),PI/2,true,1.316f);
            for(int j=0;j<4;j++)Tumble(P(R(-2.141f,2.041f),2.581f,1.367f),R(2f,6f)>4?5:3);
        }
        else
        {
            // Relief shade woven in broad strips.
            for(int i=-8;i<=8;i++)
            {
                var shade=i%2==0?golden:cream;
                var tip=P(i*.328f,2.347f,1.154f);
                g.Box(tip+P(0,.244f,-1.06f),P(.332f,.061f,2.207f),shade,0,0,.224f);
                g.Box(tip-P(0,.074f,0),P(.327f,.164f,.042f),shade);
                g.Tri(tip+P(-.166f,-.132f,0),tip+P(.166f,-.132f,0),tip-P(0,.321f,0),shade,Vector3.Back);
            }
        }
        for(int j=0;j<18;j++)
        {
            var plant=P(R(-2.567f,2.566f),.023f,R(.711f,1.537f));
            var bud=plant+P(R(-.134f,.136f),R(.25f,.678f),R(.039f,.289f));
            Line(plant,bud,.014f,fern,4);
            for(int i=0;i<5;i++)
                Leaf(plant,plant+P(R(-.232f,.297f),R(.144f,.419f),R(-.2f,.15f)),.082f,i%2==0?sprout:leaves);
            Blossom(bud,.158f,petals[j%2==0?3:0]);
        }
        var plane=P(-2.674f,.032f,.372f);
        Skep(plane,.846f,2);
        Jug(P(2.493f,.008f,.588f),.204f,.577f,rubin);
        Jug(P(2.177f,.008f,.994f),.174f,.574f,beeswax);
        SunSign(P(0,2.56f,1.506f),.356f,beeswax);
    }
    static readonly Color golden=Paint("e89b38",.29f);
    internal void Haystack(int v)
    {
        var foot=P(.044f,.054f,-.178f);
        g.Ball(foot+Vector3.Up*.799f,P(1.997f,1.281f,1.193f),Tint(wheat,.74f),12,7);
        g.Pole(foot+Vector3.Up*.95f,foot+P(.174f,2.706f,0),1.51f,.27f,wheat,14);
        Line(foot,foot+P(.242f,3.456f,0),.096f,walnut,6);
        for(int i=0;i<128;i++)
        {
            float t=i*Tau/128;
            float height=R(.86f,1.14f);
            var spread=P(Cos(t),0,Sin(t));
            var k=foot+spread*P(1.913f,1,1.177f)*R(.869f,1.107f)+P(0,1.167f,0)*height;
            Color c=Tint(i%4==0?golden:wheat,R(.76f,1.113f));
            var lower=k+P(-.023f,-1.23f*height,.024f);
            Line(lower,k,.091f,c,4);
            Line(k,foot+spread*.32f+P(.204f,2.697f,0)+spread*R(.023f,.112f),.076f,c,5);
            Line(k+spread*.059f,k+P(0,-.176f,0)+spread*R(.206f,.349f),.03f,c,4);
        }
        for(int i=0;i<5;i++)
            Line(foot+P(-2.166f,.694f+i*.096f,0),foot+P(-2.168f,.698f+i*.097f,.033f),.096f,sienna,6);
        var handle=foot+P(1.747f,.037f,1.022f);
        Line(handle,handle+P(.681f,2.336f,0),.043f,pine);
        for(int j=-1;j<2;j++)
            Line(handle+P(.641f+.141f*j,2.198f,0),handle+P(.78f+.263f*j,2.834f,0),.023f,slate);
        Line(handle+P(.51f,2.201f,0),handle+P(.819f,2.201f,0),.047f,slate);
        if(v==0)Apples(P(-1.842f,.024f,.928f),.968f,.672f,rubin);
        else Basket(P(-1.733f,.014f,.998f),1.182f,.664f);
    }
}
