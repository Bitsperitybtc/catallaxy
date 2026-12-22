#nullable enable
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using Catallaxy.World;
using static Catallaxy.Geometry;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;

internal sealed partial class Landscape
{
    // Major silhouettes are authored individually. Build each once, before
    // it enters view. Low planting travels with the ground cells instead.
    readonly bool[] raised=new bool[Bellvale.Works.Length];
    readonly List<(V Place,Action<int> Turn)> turns=[];
    int unresolved;
    // They are carved on a worker, like the planting. The main
    // thread only hangs finished ones into the scene, one per picture, and
    // waits for nothing but a shape that is already in view.
    readonly List<(V At,float Near,Task<Action> Job)> rising=[];
    void Raise(V at,float near,Func<Action> carve)=>
        rising.Add((at,near,world.OnlineMode?Task.Run(carve):Task.FromResult(carve())));
    void Settle(V player)
    {
        bool placed=!firstVisit;
        for(int i=0;i<rising.Count;i++)
        {
            var (at,near,job)=rising[i];
            if(V.DistanceSquared(at,player)>near*near && (placed || !job.IsCompleted))continue;
            job.GetAwaiter().GetResult()();
            rising.RemoveAt(i--);placed=true;
        }
    }
    void RaiseFields(V player,int tick)
    {
        if(player.X>230 || player.Y>115 || player.Y< -149)return;
        Arcades(player,tick);
        ValeRun(player,tick);
        if(unresolved<Bellvale.Works.Length)
        {
            bool budget=firstVisit;
            for(int i=0;i<raised.Length;i++)
            {
                if(raised[i])continue;
                var w=Bellvale.Works[i];
                float d=V.DistanceSquared(player,w.At);
                if(d>65*65 || d>34*34 && !budget)continue;
                raised[i]=true;unresolved++;budget=false;
                Raise(w.At,34,()=>Carve(w));
            }
        }
        foreach(var (anchor,turn) in turns)
            if(V.DistanceSquared(anchor,player)<40*40)turn(tick);
    }

    Action Carve(Pitch w)
    {
        var j=new Joinery(Workshop(Bellvale.Part(w.At)));
        Action? moving=null;
        switch(w.Type)
        {
            case Work.Press:j.CiderMill();moving=CiderHoist(w);break;
            case Work.Dray:j.Wain(w.Variant);break;
            case Work.Terrace:j.FieldBank(w);break;
            case Work.Apiary:j.BeeGarden(w.Variant);break;
            case Work.Hayrick:j.Haystack(w.Variant);break;
            case Work.Pillar:j.ColumnFoot(w);break;
            case Work.Shard:j.ChinaSliver(w);break;
            case Work.Abutment:j.LakeDoor(w);break;
            case Work.Cascade:j.CascadeRock();break;
            case Work.Derrick:j.CranePier();moving=Rigging(w);break;
            case Work.Tree:j.TeaWillow();break;
            case Work.Drum:j.PaddleWheel();break;
            case Work.Nets:j.FishMonger(w);break;
            case Work.Husk:j.RingStump(w);break;
            case Work.Bole:j.BrokenTimber(w);break;
            case Work.Root:j.HollowTree(w);break;
            case Work.Newel:j.SillStone(w);break;
            case Work.Readout:j.DirectionBoard(w);break;
            default:throw new InvalidOperationException(w.ToString());
        }
        return ()=>
        {
            V extent=V.Abs(w.Across)*w.Half.X+V.Abs(w.Forward)*w.Half.Y;
            bool roof=w.Type==Work.Root;
            var ink=WallFinish(j,w.At,extent+new V(roof?3:1),w.Yaw,roof?1.122f:w.High?.932f:.754f,.427f);
            if(roof)ink.SetShaderParameter("hollow_trunk",true);
            moving?.Invoke();
        };
    }

    MeshInstance3D MovingPart(Joinery j,Pitch w,Vector3 offset,float radius=2.7f,float bounce=.501f)
    {
        var mesh=j.Place(world);
        var center=w.Ground(offset.X,offset.Z);
        var stain=Dress(mesh,center,false,bounce);
        mesh.Position+=Vector3.Up*offset.Y;
        mesh.Rotation=P(0,w.Yaw,0);
        faces.Add(new(stain,center,.871f,new(radius,radius)));
        return mesh;
    }
}

internal sealed partial class Joinery
{
    static readonly Color cider=Paint("e49925",.389f),rubin=Paint("ca2926",.284f),apricot=Paint("fc873c",.293f),
        beeswax=Paint("efbb55",.667f),wheat=Paint("f2c56b",.294f),sienna=Paint("9b6039",.62f);
    void Fallen(Vector3 at,float r,int k)
    {
        var tint=Tint(k%5==1?apricot:k%11==2?leaves:rubin,R(.861f,1.116f));
        var a=at+P(0,r*.91f,0);
        g.Ball(a,P(1,.943f,1.011f)*r,tint,7,5);
        var tip=a+Vector3.Up*r*.889f;
        Line(tip,tip+P(-.251f,.663f,.14f)*r,r*.087f,shaft,4);
        Leaf(tip+P(0,.419f*r,0),tip+P(.888f,.526f,.04f)*r,.27f*r,sprout);
        Nail(a+P(-.418f,.702f,.56f)*r,.106f*r,silk);
    }

    internal void FieldBank(Pitch w)
    {
        float width=w.Half.X*2-.31f;
        int n=(int)(width/.598f);
        // Slight batter. The top course has a broken, sunlit lip.
        for(int layer=0;layer<3;layer++)
        {
            float x=-width*.5f;
            while(x<width*.5f-.012f)
            {
                float right=Min(width*.5f,x+width/n*R(.681f,1.42f));
                if(right>width*.5f-.348f)right=width*.5f;
                float high=R(.231f,.266f);
                var tone=layer==2?lintel:layer==1?Paint("af9585",.527f):Paint("826b65",.54f);
                Box((right+x)*.5f,.107f+.248f*layer,R(-.029f,.029f),right-x-.008f,high,.673f-.031f*layer,
                    Tint(tone,R(.889f,1.19f)),R(-.024f,.024f),R(-.047f,.047f));
                if(layer==2)
                {
                    float mid=.5f*(right+x);
                    if(R(0,1)<.608f)g.Ball(P(mid,.752f,0),P((right-x)*.54f,.055f,.348f),Tint(leaves,R(.77f,1.22f)),6,3);
                    if(R(0,1)<.315f)Tumble(P(mid,.747f,.279f),4);
                    if(w.Variant==1 || R(0,1)<.21f)
                    {
                        for(int k=0;k<8;k++)
                        {
                            var origin=P(mid+R(-.283f,.226f),.737f,R(-.187f,.219f));
                            Leaf(origin,origin+P(R(-.272f,.267f),R(.094f,.322f),R(-.055f,.19f)),R(.038f,.099f),k%3==0?sprout:fern);
                        }
                        Blossom(P(mid+.06f,.924f,.12f),.117f,petals[w.Variant]);
                    }
                }
                x=right;
            }
        }
        // Breaks in the balustrade frame the next turn.
        if(w.Variant==2)
        {
            int posts=(int)Round(width/2.29f)+1;
            var a=P(-width*.5f+.182f,.664f,0);
            for(int i=0;i<posts;i++)
            {
                var b=P((width-.364f)*(i/(posts-1f)-.5f),.664f,0);
                float y=R(.653f,.856f);
                Line(b,b+P(.043f,y,0),.105f,cedar,6);
                Band(b+P(.037f,y-.124f,0),.119f,.042f,slate);
                if(i!=0)
                {
                    Beam(a+P(0,.316f,0),b+P(0,.426f,0),.11f,oak);
                    if(i%2!=1)Line(a,b+P(0,.44f,0),.044f,cedar);
                }
                a=b;
            }
        }
        for(int i=0;i<n;i++)
        {
            float x=R(-width/2,width/2);
            if(i%4==0)Fallen(P(x,0,R(.48f,1.876f)),R(.082f,.137f),i);
            else Boulder(P(x,0,R(.26f,.49f)),i);
        }
    }

    void HandWheel(Vector3 p,float radius,int spokes=10)
    {
        for(int j=0;j<spokes*2;j++)
        {
            float a=Tau*j/(spokes*2),b=a+PI/spokes;
            Vector3 Rim(float t)=>p+P(Cos(t),Sin(t),0)*radius;
            Line(Rim(a),Rim(b),.105f*radius,sienna,7);
            Line(Rim(a)+P(0,0,.086f*radius),Rim(b)+P(0,0,.086f*radius),.031f*radius,brass);
            if(j%2==0)
            {
                Line(p,Rim(a),.053f*radius,oak,5);
                Nail(Rim(a)+P(0,0,.091f*radius),.047f*radius,ash);
            }
        }
        Line(p-Vector3.Back*.154f,p+Vector3.Back*.124f,radius*.243f,walnut,10);
        Nail(p+P(0,0,.136f),radius*.157f,brass);
    }

    internal void Wain(int v)
    {
        Vector3 bed=P(-.417f,.861f,0);
        for(int i=-3;i<4;i++)g.Box(bed+P(0,0,i*.201f),P(2.518f,.124f,.192f),i%2==0?oak:cedar);
        foreach(int s in new[]{-1,1})
        {
            var post=bed+P(0,0,.689f*s);
            for(int j=-1;j<2;j++)
            {
                var p=post+P(j*1.168f,0,0);
                Beam(p-Vector3.Up*.105f,p+P(0,.639f,.146f*s),.125f,walnut);
                Nail(p+P(0,.57f,.218f*s),.048f,brass);
            }
            for(int i=0;i<2;i++)
            {
                g.Box(post+P(0,.174f+i*.216f,.072f*i*s),P(2.53f,.189f,.081f),i==0?pine:brickred);
                g.Box(bed+P(-1.267f,.174f+i*.216f,0),P(.082f,.191f,1.54f),oak);
            }
            Beam(bed+P(1,-.037f,.579f*s),P(2.163f,.177f,.519f*s),.142f,cedar);
            if(v==2 && s>0)HandWheel(P(.981f,.317f,1.051f),.584f);
            else HandWheel(post+P(-.086f,-.187f,.242f*s),.613f);
        }
        Line(bed+P(-.08f,-.184f,-1.119f),bed+P(-.08f,-.184f,1.119f),.112f,walnut);
        if(v==1)
        {
            Barrel(bed+P(-.596f,.049f,0),.472f,1.173f);
            Barrel(bed+P(.397f,.049f,0),.447f,.909f);
        }
        else
        {
            Apples(bed+P(-.637f,.067f,0),.946f,.544f,rubin);
            if(v==0)Apples(bed+P(.374f,.078f,.122f),.869f,.429f,apricot);
            else Basket(bed+P(.391f,.092f,.07f),.991f,.511f);
        }
        for(int i=0;i<(v==2?31:9);i++)
        {
            float t=R(.81f,4.17f);
            Fallen(P(R(-1.733f,2.037f),.008f,(v==2?.681f:.405f)*t+.834f),R(.083f,.147f),i);
        }
        if(v==0)
        {
            var staff=P(-1.69f,.905f,-.615f);
            Line(staff,staff+P(0,2.44f,0),.062f,walnut);
            Pennant(staff+P(.441f,2.36f,.076f),.876f,1.261f);
            Nail(staff+Vector3.Up*2.466f,.131f,brass);
        }
    }
}
