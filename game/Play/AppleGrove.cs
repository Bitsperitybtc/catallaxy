using System;
using Catallaxy.World;
using Godot;
using static Catallaxy.Geometry;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;
internal sealed partial class Landscape
{
    // A trained apple tree forks low, then puts its weight in the two
    // outside boughs. Paint the twigs before the individual sprays.
    readonly ImageTexture[] apples=new ImageTexture[12];
    static Pixels TrainedApple(int count)
    {
        var dice=new Random(57964+count*2033);
        float F()=>dice.NextSingle();
        int R(int a,int b)=>dice.Next(a,b+1);
        var p=new Pixels(314,268);
        bool inFruit=count%4==0;
        var shade=new Color("402c30");
        var wood=new Color("694337");
        var sun=new Color("b3764d");
        var lichen=new Color("ad9b67");
        void Limb(int x,int y,int u,int v,int r,int end)
        {
            int steps=Math.Max(4,Math.Max(Math.Abs(x-u),Math.Abs(y-v)));
            for(int layer=0;layer<3;layer++)
            for(int i=0;i<=steps;i++)
            {
                float t=i/(float)steps;
                int a=(int)Round(x+t*(u-x)),b=(int)Round(y+t*(v-y)),w=(int)Round(r+(end-r)*t);
                if(layer==0)p.Oval(a,b,w,w,shade);
                if(layer==1)p.Oval(a-w/6,b-w/6,(int)(w*.801f),(int)(w*.773f),wood);
                if(layer==2)p.Oval(a-(int)(.56f*w),b-w/3,w/5,w/4,sun);
            }
            if(r<6)return;
            for(int i=0;i<13;i++)
            {
                float t=F();
                int a=(int)(x+(u-x)*t)+R(-r/2,r/3);
                int b=(int)(y+(v-y)*t);
                p.Line(a,b,a+(int)((u-x)*.131f),b+(int)((v-y)*.127f),i%3==0?sun:shade);
            }
        }
        // Low runners, patches of lichen and a dark healed pruning cut.
        int top=R(114,152),bend=R(-18,26);
        for(int i=-3;i<=3;i++)
        {
            int x=156+i*13+R(-6,4);
            Limb(x,258-R(0,7),x-i*4,248,2,6);
            Limb(x-i*4,248,159,230,6,9);
        }
        Limb(155,239,163+bend,204,17,14);
        Limb(163+bend,204,146+bend,171,14,12);
        Limb(146+bend,171,top,123,12,8);
        for(int i=0;i<16;i++)
        {
            int x=159+bend+R(-5,5),y=202+R(-6,11);
            p.Line(x,y,x-1,y-2,lichen,R(0,1));
        }
        p.Oval(162+bend,202,5,7,shade);p.Oval(161+bend,202,4,5,sun);p.Oval(161+bend,202,2,3,wood);
        var sprays=new System.Collections.Generic.List<(int X,int Y,int S,float Light)>();
        for(int s=-1;s<2;s+=2)
        {
            int elbow=157+R(34,54)*s;
            int edge=154+R(78,98)*s;
            int y=R(140,167);
            Limb(160+bend,190,elbow,165,10,7);
            Limb(elbow,165,edge,y,8,6);
            Limb(edge,y,edge+s*17,y-49,6,3);
            for(int j=0;j<4;j++)
            {
                int ex=edge+s*R(-37,18),ey=y+R(-63,3);
                Limb(edge,y,ex,ey,4,2);
                sprays.Add((ex,ey,R(20,30),.22f+(y-ey)/145f));
            }
            for(int i=0;i<4;i++)
            {
                int a=152+R(2,89)*s,b=R(55,128);
                Limb(elbow,165,a,b,5,2);
                sprays.Add((a,b,R(23,38),.39f));
            }
        }
        Limb(top,141,top+38,89,6,4);
        Limb(top+38,90,top+21,46,4,2);
        // Accents break the lower edges before the canopy masses go in.
        for(int i=0;i<10;i++)sprays.Add((158+R(-64,67),R(109,158),R(18,33),.32f+F()*.14f));
        for(int i=0;i<14;i++)sprays.Add((156+R(-79,72),R(75,108),R(24,36),.366f+F()*.29f));
        for(int i=0;i<11;i++)sprays.Add((145+R(-47,65),R(42,72),R(24,38),.41f+F()*.292f));

        var deep=new Color("264242");
        var green=new Color(inFruit?"61883d":"638047");
        var lime=new Color("cfd55e");
        var bloom=count%3;
        var low=new Color(bloom==0?"94606a":bloom==1?"ad5869":"af8069");
        var silk=new Color(bloom==0?"f3bfbb":bloom==1?"ee989d":"eed3ab");
        var bright=new Color(bloom==1?"ffe4cc":"fff4de");
        foreach(var (cx,cy,w,exposure) in sprays)
        {
            int h=(int)(w*(.49f+.358f*F()));
            p.Oval(cx,cy,w,h,deep.Lerp(green,.215f));
            bool full=!inFruit && F()<.819f;
            for(int j=0;j<132;j++)
            {
                float a=Tau*F(),d=Sqrt(F()),x=Cos(a)*d,y=Sin(a)*d;
                int u=cx+(int)(x*w),v=cy+(int)(y*h);
                float light=Math.Clamp(exposure-.252f*x-.435f*y+F()*.31f-.146f,0,1);
                var tint=light<.52f?deep.Lerp(green,light/.52f):green.Lerp(lime,(light-.52f)/.48f);
                int r=R(2,5);
                p.Oval(u,v,r,r-1,tint);
                for(int k=0;k<4;k++)
                {
                    int tx=u+R(-7,7),tz=v+R(-3,4);
                    var leaf=Tint(tint,.734f+F()*.43f);
                    p.Line(tx,tz,tx+R(-2,3),tz-R(1,6),leaf,1);
                }
            }
            for(int j=0;j<(full?16:4);j++)
            {
                float a=Tau*F(),d=Sqrt(F()),x=Cos(a)*d,y=Sin(a)*d;
                int u=cx+(int)(x*w),v=cy+(int)(y*h*.79f)-h/3;
                float light=Math.Clamp(exposure-.202f*x-.361f*y+F()*.21f-.038f,0,1);
                if(inFruit)
                {
                    if(F()<.68f)continue;
                    v+=h;
                    p.Line(u,v,u+2,v-5,wood,1);
                    p.Oval(u,v,5,5,new("742332"));
                    p.Oval(u-1,v-1,4,4,Tint(new("e53a28"),.816f+.33f*light));
                    p.Oval(u-2,v-3,1,1,new("ffbf64"));
                    continue;
                }
                var blush=light<.56f?low.Lerp(silk,light/.56f):silk.Lerp(bright,(light-.56f)/.44f);
                for(int k=0;k<R(3,7);k++)
                {
                    int du=u+R(-7,7),dv=v+R(-6,6),r=R(2,4);
                    p.Oval(du,dv+1,r+1,r,Tint(low,.674f+.389f*light));
                    var tint=k%2==0?blush:blush.Lerp(bright,.38f);
                    p.Line(du-r,dv,du+r,dv-r/2,tint,1);
                    p.Line(du,dv+r,du-1,dv-r,tint,1);
                    p.Line(du,dv,du-2,dv-2,tint.Lerp(bright,.694f),1);
                    p.Oval(du,dv,1,1,k%2==1?new Color("d86d40"):new Color("f5bd48"));
                }
            }
        }
        return p;
    }
    static bool OrchardCountry(V q)=>q.X< -31.5f && q.X> -126 && Abs(q.Y)<Min(68,-q.X*.862f+6);
    static bool KeepView(V p)
    {
        foreach(var part in Bellvale.Works)
        {
            if(part.Type==Work.Terrace)continue;
            var d=p-part.At;
            if(Abs(d.X)<part.Half.X+2.86f && d.Y>=-part.Half.Y-1 && d.Y<part.Half.Y+7.61f)return true;
        }
        return false;
    }
    void GroveRow(Cell cell,int tx,int ty,Geometry g)
    {
        if(tx< -6 || tx>=-1 || Math.Abs(ty)>3)return;
        // Jitter along one set of furrows, allocated to a single ground
        // cell each. Crossing the corner cannot duplicate an apple tree.
        Random dice=new(unchecked(tx*34721+ty*9119+918293));
        float F()=>dice.NextSingle();
        var drift=new Geometry();
        for(int i=0;i<4;i++)
        for(int j=0;j<3;j++)
        {
            float x=tx*Width+1.684f+i*6+.68f*j+(F()-.5f)*1.865f;
            float z=ty*Width+4.02f+j*8+1.81f*Sin(.096f*x-.017f*ty)+(F()-.5f)*1.54f;
            var q=new V(x,z);
            if(!OrchardCountry(q) || !Bellvale.Bounds(q) || !Province.Open(q) ||
                InFurrow(x,z) || KeepView(q) || V.DistanceSquared(q,new(-77,-41))<36 ||
                V.DistanceSquared(q,new(-84,33))<168 || V.DistanceSquared(q,new(-62,-22))<32)continue;
            float s=.781f+.344f*F();
            int choice=dice.Next(12);
            if((i+j+ty*17)%3==0)choice=choice/4*4;
            var b=apples[choice]??=CanopiesByBank.Orchard[choice].Value.Texture();
            var basePos=P(x,.013f,z);
            Pixels.Shadow(cell.Site,treeShadow,basePos,2.964f*s);
            Pixels.Shadow(cell.Site,treeShadow,basePos+P(.87f,.013f,.984f)*s,3.789f*s);
            var trunk=Pixels.Place(cell.Site,b,.0231f*s,basePos);
            trunk.FlipH=F()<.5f;
            cell.Crowns.Add((trunk,q,1.353f*s));
            if(choice%4!=0)
            {
                var r=new Random((int)(x*9186+z*10262));
                float B()=>r.NextSingle();
                for(int j2=0;j2<7;j2++)
                {
                    var color=new Color(j2%3==0?"ffd0ae":"fff3df");
                    PatchBlossom(drift,basePos+P(B()*3.018f-1.6f,3.239f+B()*2.832f,B()*3.62f-1.62f)*s,
                        .051f+B()*.052f,new Color(color,.012f+B()*.974f));
                }
            }
            for(int t=0;t<45;t++)
            {
                float a=F()*Tau,r=.48f+F()*2.75f*s;
                var m=basePos+P(Cos(a)*r,-.002f,r*.646f*Sin(a));
                var tint=t%3==0?new Color("ffe9c9"):new Color("f5a8a2");
                if(choice%4==0)
                {
                    if(t>5)break;
                    g.Ball(m,P(.116f,.111f,.114f),t%3==0?new("dea338"):new("b93127"),6,4);
                }
                else
                {
                    var r1=P(.039f,0,.068f).Rotated(Vector3.Up,a);
                    var r2=r1.Cross(Vector3.Up)*.576f;
                    g.Quad(m-r2,m+r1,m+r2,m-r1,tint,Vector3.Up);
                }
            }
        }
        if(drift.Filled)
        {
            var petals=drift.Build(cell.Site,false);
            petals.MaterialOverride=blossom;petals.ExtraCullMargin=10;
        }
        static bool InFurrow(float x,float z)=>ValeInk.Road(x,z)<2.477f || Bellvale.Built(new(x,z),1.473f);
    }
}
