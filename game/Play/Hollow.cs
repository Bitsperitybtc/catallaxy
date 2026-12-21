using System;
using Catallaxy.World;
using Godot;
using static Catallaxy.Geometry;
using static System.MathF;
namespace Catallaxy.Play;

internal sealed partial class Joinery
{
    static readonly Color
        boleBrown=Paint("744237",.706f),pith=Paint("dcb078",.682f),standing=Paint("4a3839",.669f),
        myrtle=Paint("31534b",.294f),frond=Paint("507537",.293f),sunLeaf=Paint("87a754",.268f),
        ochre=Paint("b36534",.626f),saffron=Paint("ec8739",.438f),
        fungus=Paint("b53225",.293f),darkFern=Paint("2d6d56",.294f),senna=Paint("c89542",.288f),
        tea=Paint("b0c64c",.262f),rot=Paint("664339",.692f);

    // Curl of a young fern. The last three pairs close back over the rachis.
    void Brake(Vector3 origin,float angle,float size,int colour)
    {
        var dir=P(Cos(angle),0,Sin(angle));
        var across=P(-dir.Z,0,dir.X);
        var last=origin;
        var shade=(colour%5) switch{0=>frond,1=>darkFern,2=>sunLeaf,3=>senna,_=>tea};
        int pairs=8+colour%3;
        for(int i=1;i<=pairs;i++)
        {
            float t=(float)i/pairs;
            float y=Sin(t*2.176f)*.677f;
            var center=origin+size*(dir*(t*t*.87f)+Vector3.Up*y);
            Line(last,center,.018f*size,Tint(tea,.764f),4);
            var toward=(center-last).Normalized();
            float w=size*(Sin(t*2.91f)*.181f+.087f)*(1.09f-.254f*t);
            if(i>1)
            {
                for(int s=-1;s<2;s+=2)
                {
                    var q=last.Lerp(center,.574f-.16f*s);
                    var point=q+w*(across*s+toward*(.429f+.748f*t)+P(0,.141f,0));
                    Leaf(q,point,w*.24f,Tint(shade,.664f+.339f*t+R(-.094f,.115f)));
                }
            }
            last=center;
        }
    }

    void WoodEar(Vector3 p,float angle,float r,int n)
    {
        var dir=P(Cos(angle),.181f,Sin(angle));
        var side=P(-dir.Z,0,dir.X);
        var c=n%3==0?fungus:n%3==1?saffron:ochre;
        Vector3 Edge(int i,float size,float dy)
        {
            float a=(i-5)*.291f;
            var dome=Vector3.Up*(dy+.11f*Sin(7*a+.32f));
            return p+(dir*Cos(a)+side*.774f*Sin(a)+dome)*r*size;
        }
        var high=p+P(0,.471f*r,0);
        for(int k=0;k<10;k++)
        {
            var a=Edge(k,1,.0f);var b=Edge(k+1,1,.0f);
            var m=Edge(k,.731f,.16f);var q=Edge(k+1,.731f,.16f);
            var u=Edge(k,1,-.169f);var v=Edge(k+1,1,-.169f);
            g.Tri(high,m,q,Tint(c,.93f+.112f*Cos(k*.83f)),Vector3.Up);
            g.Quad(m,a,b,q,Tint(c,1.317f),Vector3.Up);
            g.Quad(a,b,v,u,clayWhite,dir);
            g.Tri(p,u,v,Tint(pith,.563f),Vector3.Down);
            if(k%3==0)Nail(m+P(0,.028f*r,0),.071f*r,cream);
        }
    }
    void MossCrown(Vector3 q,float size,int n)
    {
        g.Ball(q,P(size,.392f*size,.847f*size),n%3==0?darkFern:frond,11,5);
        for(int i=0;i<38;i++)
        {
            float k=i*2.39996f;
            float r=size*R(.207f,.98f);
            var d=P(Cos(k),0,Sin(k));
            var a=q+d*r+Vector3.Up*(.361f*size*(1-r*r/(size*size)));
            var shade=i%3==0?myrtle:i%2==1?sunLeaf:leaves;
            Leaf(a,a+d*R(.084f,.391f)*size+P(0,R(.048f,.289f),.058f),R(.081f,.183f),shade);
            if(n%2==0 && i%5==1)Blossom(a+P(0,.14f,.038f),.109f,petals[n%5]);
        }
    }

    internal void HollowTree(Pitch w)
    {
        // Work.Root gives one cut side of the tree. The arch meets at the
        // crown and opens fully onto the footpath at both ends.
        int s=w.Variant;
        float half=Bellvale.LogHalf,bore=Bellvale.LogBore;
        float mid=-s*(bore+Bellvale.LogShell*.5f);
        const int rows=21,columns=14;
        for(int k=0;k<(s==1?9:24);k++)R(0,1);
        Vector3 Rim(float t,float v,float skin)
        {
            float a=PI*.5f*v;
            float crack=.094f*Sin(87.49f*v)*Sin(13.71f*v+.25f)+.048f*Cos(13*v+18.761f*t);
            float r=bore+skin*(Bellvale.LogShell+crack);
            float wave=.071f*Sin(t*9.39f+.538f)+.038f*Cos(t*4.974f);
            float h=v<0?1.183f+v*1.377f:1.183f+(r+.16f)*Sin(a);
            float z=v<0?r:r*Cos(a);
            float end=t<0?-.134f:.319f;
            float ragged=Sin(v*55.14f+end*4.3f)+.39f*Sin(v*36.345f);
            float x=t*(half+(end+.311f*ragged)*Pow(Abs(t),4));
            return P(x,h+wave,mid+s*(z+.066f*Sin(2.412f*t)*Max(0,1-v)));
        }
        for(int i=-3;i<rows;i++)
        {
            float a=i<0?i/3f:(float)i/rows;
            float b=i<0?(i+1)/3f:(i+1f)/rows;
            float scale=R(.88f,1.127f);
            var rough=i<0?standing:i%4==0?walnut:boleBrown;
            float ridge=R(.994f,1.21f);
            var blank=Tint(b<.41f?rough:b>.719f?frond:rough,scale);
            for(int j=0;j<columns;j++)
            {
                float from=j*2f/columns-1,to=(j+1)*2f/columns-1;
                Vector3 p=Rim(from,a,ridge),q=Rim(from,b,ridge),u=Rim(to,a,ridge),r=Rim(to,b,ridge);
                Vector3 y=Rim(from,a,0),z=Rim(from,b,0),m=Rim(to,a,0),n=Rim(to,b,0);
                g.Quad(p,q,r,u,Tint(blank,R(.834f,1.217f)),p-y);
                g.Quad(y,z,n,m,Tint(standing,scale*.737f),y-p);
                g.Quad(p,y,m,u,Tint(rough,.731f),p-q);
                if(j==0 || j+1==columns)
                {
                    bool east=j>0;
                    var aim=east?Vector3.Right:Vector3.Left;
                    var inside=east?m:y;
                    var inner=east?n:z;
                    var outside=east?u:p;
                    var outer=east?r:q;
                    for(int k=0;k<6;k++)
                    {
                        float t=k/6f,f=(k+1)/6f;
                        g.Quad(inside.Lerp(outside,t),inner.Lerp(outer,t),inner.Lerp(outer,f),inside.Lerp(outside,f),
                            k==5?boleBrown:Tint(pith,.894f+.137f*Sin(k*11.41f)),aim);
                    }
                }
                if(i%2==0 && j%3!=0)
                {
                    var lo=p.Lerp(q,.343f);var hi=u.Lerp(r,.359f);
                    Line(lo,hi,.029f,i%4==0?standing:ochre,4);
                }
            }
        }
        for(int j=0;j<12;j++)
        {
            float x=R(-.912f,.898f);
            var place=Rim(x,R(.586f,.953f),.891f);
            MossCrown(place,R(.529f,.95f),j);
            if(j%2==0)Brake(place+P(0,.176f,0),R(.21f,3.319f),R(.619f,1.112f),j%5);
            if(j%4==0)
            {
                var off=place+P(0,.131f,.169f);
                g.Pole(off,off+P(-.17f,.869f,.318f),.369f,.174f,walnut,8);
                g.Pole(off+P(-.169f,.837f,.311f),off+P(-.19f,.917f,.312f),.169f,.171f,pith,8);
                Brake(off+P(-.19f,.917f,.312f),s*.431f+j*.717f,.791f,j);
            }
        }
        for(int i=0;i<14;i++)
        {
            var p=Rim(R(-.983f,.935f),R(-.611f,.522f),1.028f);
            WoodEar(p,s*PI*.5f+R(-.41f,.59f),R(.23f,.596f),i);
            if(i%2==1)
            {
                Tumble(p+P(0,.077f,s*.261f),7,.03f);
                Tumble(p+P(.142f,.141f,s*.148f),8,-.028f);
            }
        }
        for(int i=0;i<7;i++)
        {
            float t=(i-3)*.286f;
            var place=Rim(t,-.129f,.96f);
            var goal=place+P(.194f,-.95f,s*R(.442f,1.281f));
            g.Pole(place,goal,.243f,.057f,standing,7);
            Brake(goal,.7f*i,.881f,i%4);
        }
        var lamps=Rim(s*.941f,-.331f,.22f);
        var stem=lamps+P(s*.57f,1.979f,.0f);
        Line(lamps,stem,.118f,wharf);
        Lantern(stem,.939f,tideBlue);
        RiverKite(stem+P(.091f,.998f,.014f),.938f,.244f);
    }
}
