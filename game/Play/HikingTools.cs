using System;
using System.Collections.Generic;
using Catallaxy.World;
using Godot;
using static System.MathF;
using static Catallaxy.Geometry;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;
internal sealed partial class SpellArt
{
    readonly List<MeshInstance3D> kettles=[],benches=[],signals=[],flight=[],elytrons=[];
    MeshInstance3D pot=null!,worktop=null!,stand=null!,bug=null!,elytron=null!;

    void HikingTools()
    {
        Color old=new("a74224"),light=new("ffa94e"),trim=new("ffe499"),oak=new("622c27"),
           iron=new("273341"),tin=new("7899ac"),teal=new("238e8e"),blue=new("61f5ec");
        var g=new Geometry();
        for(int i=0;i<5;i++)
        {
            float a=Tau*i/5;
            var q=P(Sin(a),0,Cos(a));
            g.Pole(q*.58f+P(0,.09f,0),q*.18f+P(0,.11f,0),.087f,.081f,oak,7);
            g.Ball(q*.16f+P(0,.22f,0),P(.077f,.21f,.079f),i%2==0?light:trim,6,5);
            g.Pole(q*.537f,q*.236f+P(0,.41f,0),.061f,.044f,iron);
        }
        g.Ball(P(0,.691f,0),P(.55f,.39f,.55f),old,15,9);
        g.Pole(P(0,.762f,0),P(0,.811f,0),.572f,.563f,light,17);
        g.Pole(P(0,.722f,0),P(0,.751f,0),.563f,.57f,trim,17);
        g.Pole(P(0,.939f,0),P(0,.988f,0),.472f,.468f,iron,14);
        g.Pole(P(0,.99f,0),P(0,1.016f,0),.404f,.405f,teal,14);
        g.Pole(P(.19f,.862f,.02f),P(.354f,1.368f,.011f),.036f,.056f,oak);
        for(int i=1;i<=16;i++)
        {
            Vector3 Arc(float a)=>P(.592f*Cos(a),.713f+.779f*Sin(a),-.25f*Sin(a));
            g.Pole(Arc((i-1)*PI/16),Arc(i*PI/16),.036f,.036f,iron);
        }
        pot=g.Build(root);pot.Visible=false;

        g=new();
        foreach(int s in new[]{-1,1})
        foreach(int h in new[]{-1,1})
        {
            var leg=P(.68f*s,0,.369f*h);
            g.Pole(leg,leg+P(-.12f*s,.91f,0),.069f,.09f,oak);
            g.Box(leg+P(0,.07f,0),P(.174f,.132f,.178f),light);
        }
        for(int i=0;i<4;i++)g.Box(P(0,.93f,(i-1.5f)*.228f),P(1.81f,.176f,.219f),i%2==0?oak:old);
        g.Box(P(.414f,1.03f,0),P(.684f,.023f,.589f),trim,-.15f);
        g.Box(P(.44f,1.052f,.05f),P(.356f,.035f,.289f),teal,.29f);
        for(int i=-1;i<2;i++)
        {
            var q=P(-.371f+.089f*i,1.02f,-.21f+.207f*i);
            g.Pole(q,q+P(.07f,.631f+.143f*i,.036f),.121f,.107f,tin,8);
            g.Pole(q+P(.07f,.61f+.143f*i,.036f),q+P(.072f,.694f+.143f*i,.037f),.134f,.136f,light,8);
        }
        g.Pole(P(.501f,1.081f,.494f),P(-.276f,1.085f,.372f),.06f,.058f,light);
        g.Box(P(-.282f,1.173f,.353f),P(.242f,.201f,.364f),iron,.19f);
        worktop=g.Build(root);worktop.Visible=false;

        g=new();
        for(int i=0;i<3;i++)
        {
            var q=P(.419f*Cos(Tau*i/3),0,.419f*Sin(Tau*i/3));
            g.Pole(q,P(0,.814f,0),.062f,.083f,iron);
            g.Pole(q,q*.87f+P(0,.142f,0),.093f,.088f,light);
        }
        g.Pole(P(0,.79f,0),P(0,.92f,0),.231f,.459f,old,12);
        g.Pole(P(0,.91f,0),P(0,.969f,0),.47f,.46f,light,12);
        g.Ball(P(0,.951f,0),P(.351f,.156f,.351f),blue);
        stand=g.Build(root);stand.Visible=false;

        g=new();
        g.Ball(Vector3.Zero,P(.364f,.287f,.478f),teal,14,9);
        g.Ball(P(0,.014f,.386f),P(.296f,.237f,.235f),iron);
        foreach(int s in new[]{-1,1})
        {
            g.Ball(P(s*.158f,.071f,.54f),P(.085f,.079f,.08f),trim);
            g.Pole(P(s*.159f,.15f,.431f),P(s*.204f,.362f,.61f),.031f,.014f,light);
            for(int i=-1;i<2;i++)
                g.Pole(P(0,-.071f,i*.18f),P(s*.316f,-.233f,.149f*i),.038f,.021f,old);
        }
        g.Pole(P(0,.211f,.26f),P(0,.159f,-.386f),.128f,.054f,light);
        bug=g.Build(root);bug.Visible=false;
        g=new();
        g.Ball(P(.389f,0,0),P(.526f,.041f,.249f),trim,12,5);
        g.Ball(P(.44f,.035f,-.018f),P(.318f,.024f,.108f),blue,9,4);
        elytron=g.Build(root);elytron.Visible=false;
    }

    void HikingShow(Playfield game)
    {
        int cup=0,table=0,drone=0,tower=0,fin=0;
        if(game.View!=null)
        foreach(var o in game.View.People.Offers)
        {
            if(o.Kind<Service.Brew)continue;
            var loc=Overlay.ToolSpot(o);
            if(V.DistanceSquared(loc,game.Hero.At)<26*26)
            {
                MeshInstance3D prop=o.Kind switch {
                    Service.Brew=>Take(kettles,pot,cup++),Service.Rebuild=>Take(benches,worktop,table++),
                    _=>Take(signals,stand,tower++)};
                prop.Position=Clearing.Ground(loc);
                prop.Rotation=P(0,.236f,0);
                prop.Scale=Vector3.One*Max(.012f,Mathf.SmoothStep(46,66,game.Time-o.Started));
            }
            if(o.Kind!=Service.Explore)continue;
            float t=o.Triggered?Math.Clamp((game.Time-o.Activated)/(float)Realm.ScoutFlight,0,1):0;
            V spot=Overlay.DroneAt(o,t);
            if(V.DistanceSquared(spot,game.Hero.At)>24*24)continue;
            var beetle=Take(flight,bug,drone++);
            beetle.Position=Clearing.Ground(spot,Overlay.DroneHeight(t)+.114f*Sin(.083f*game.Time));
            float yaw=t==1?.032f*game.Time:Sign(o.Goal.X-o.At.X)*1.31f;
            beetle.Rotation=P(.116f,yaw,0);
            for(int s=-1;s<2;s+=2)
            {
                var blade=Take(elytrons,elytron,fin++);
                blade.Position=beetle.Position+beetle.Basis*P(s*.25f,.131f,-.098f);
                blade.Rotation=P(0,yaw+(s<0?PI:0),.346f+.759f*Sin(.78f*game.Time));
            }
        }
        static void Hide(List<MeshInstance3D> set,int count)
        {for(int i=count;i<set.Count;i++)set[i].Visible=false;}
        Hide(kettles,cup);Hide(benches,table);Hide(signals,tower);Hide(flight,drone);Hide(elytrons,fin);
    }
}
