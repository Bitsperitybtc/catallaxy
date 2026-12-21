using System;
using System.Linq;
using Godot;
using Catallaxy.World;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;
internal partial class Overlay
{
    void Courts(Snapshot scene)
    {
        if(Me.At.Y<462)return;
        var q=Citadel.Offset(Me.At);
        string label=scene.People.Banner==""?"Grauwacht":scene.People.Banner;
        string title=Abs(q.X-Citadel.Water)<8?Abs(q.Y)>10?"Am Mühlgraben":"Die Königsbrücke":
            q.X<Citadel.Water?"Vor der Mauer":Abs(q.X-Citadel.Gate)<4?"Das Torhaus":
            Abs(q.X-1)<8?Abs(q.Y)<10?"Zwischen den Türmen":q.Y<0?"Nordturm":"Südturm":
            Abs(q.X-Citadel.Bell.X)<11?"Der Glockenhof":"Der innere Ring";
        Box(new(508,27,415,56),Fade(ink,.91f),border);
        TextAt(title,new(716,55),21,pale,true,1,389);
        if(label!="Grauwacht")TextAt(label,new(716,98),17,gold,true,1,368,true);
        if(q.X< -45)
        {
            Box(new(36,548,337,100),Fade(ink,.89f),border);
            LabelAt("Friedlicher Besuch",55,574,19,pale,true);
            LabelAt("Die Glocke im Osten erkunden",55,609,17,muted);
            LabelAt(Keys.Label(Button.Map)+"   Lageplan",352,628,15,mint,false,-1);
        }
        foreach(var b in scene.People.Beacons)
        {
            if(b.Where is not (Site.Weir or Site.Tower))continue;
            var at=Province.Stop(b.Where).At;
            if(!OnScreen(at,314))continue;
            float age=Now-b.From;
            bool shared=b.With!="";
            float alpha=Min(1,(b.End-Now)/70f);
            if(b.Where==Site.Tower)
            {
                for(int i=0;i<3;i++)
                {
                    float phase=(age+i*64)%192/192;
                    var col=i==0 && shared?aqua:pale;
                    var a=Point(at-new V(0,5.27f),3.347f);
                    DrawArc(a,Game.Zoom*(1.9f+3.46f*phase),0,Tau,74,Fade(col,alpha*(1-phase)*.44f),2,true);
                    Light(a,Game.Zoom*2.7f,Fade(gold,(1-phase)*.556f));
                }
                if(shared)TextAt("Die Türme antworten",Point(at+new V(0,4)),17,pale,true,1,258,true);
            }
            if(Config.Reduced)continue;
            for(int i=0;i<(shared?75:33);i++)
            {
                float t=(age+19*i)%189/189;
                float r=i*2.392f+t*.963f;
                V q1=new V(Cos(r),Sin(r))*(1.17f+4.42f*t);
                if(b.Where==Site.Weir)q1.X-=3.9f;
                var point=Point(at+q1,.12f+4.3f*t);
                var color=i%3==0?aqua:gold;
                Light(point,Game.Zoom*.317f,Fade(color,alpha*Sin(t*PI)*.722f));
                Diamond(point,2.73f,Fade(pale,alpha*Sin(t*PI)));
            }
        }
    }

    void CourtMap(Snapshot view)
    {
        V origin=Citadel.Origin(Me.At);
        Vector2 At(V p)=>Plot(p+origin);
        void Patch(V a,V b,Color c)=>DrawRect(new(At(a),At(b)-At(a)),c);
        var ground=new Color("29423f");var curtain=new Color("99897b");var path=new Color("8a7560");
        var open=Game.InMatch?((Province)Sim.Ground).Doors:Access.All;
        Patch(new(-76,-35),new(76,35),ground);
        Patch(new(-76,-3),new(76,3),path);
        Patch(new(-53,-23.5f),new(-49,23.5f),path);
        Patch(new(-1,-23.5f),new(3,23.5f),path);
        Patch(new(-53,-25.5f),new(3,-21.5f),path);
        Patch(new(-53,21.5f),new(3,25.5f),path);
        Patch(new(-42.52f,-35),new(-31.48f,35),new("366e88"));
        Patch(new(-24.44f,-35),new(-21.56f,35),curtain);
        for(int i=-1;i<=1;i++)
        {
            float z=i*Citadel.Stream;
            bool sealedGate=(open&(i==0?Access.Gate:Access.Locks))==0;
            Patch(new(-43,z-3.78f),new(-31,z+3.78f),curtain);
            Patch(new(-24.78f,z-4),new(-21.22f,z+4),sealedGate?rose:path);
        }
        foreach(var b in Citadel.Homes)
        {
            Patch(b.Center-b.Half,b.Center+b.Half,new("182532"));
            Line(At(b.Center-b.Half),At(b.Center+new V(0,-b.Half.Y*1.63f)),curtain);
            Line(At(b.Center+new V(0,-b.Half.Y*1.63f)),At(b.Center+new V(b.Half.X,-b.Half.Y)),curtain);
        }
        var siege=Game.InMatch?view.People.Arena?.Fort:null;
        for(int i=0;i<2;i++)
        {
            var a=At(Citadel.Windlass(i));var flag=At(Citadel.Beacon(i));
            Diamond(a,10,ink);
            Diamond(a,7,siege?.Latched(i)==true?gold:tuskInk);
            if(siege?.Work(i)!=null)DrawArc(a,15,0,Tau,24,gold,2.4f,true);
            if(siege==null)Diamond(flag,13,mint);
            else
            {
                var tower=siege.Tower(i);
                if(tower.Owner==War.West)Diamond(flag,13,TeamColor(tower.Owner));
                else DrawRect(new(flag-Vector2.One*8,Vector2.One*16),TeamColor(tower.Owner));
                if(tower.Change>0)DrawArc(flag,17,-PI/2,-PI/2+Tau*tower.Change/Siege.Claim,30,gold,3,true);
            }
            TextAt("Winde",a+Vector2.Left*17,16,pale,false,-1,88,true);
            TextAt(i==0?"Nordturm":"Südturm",flag+Vector2.Right*21,16,pale,true,0,131,true);
        }
        var bell=At(Citadel.Bell);
        Diamond(bell,21,gold);Diamond(bell,11,ink);
        TextAt("Glocke",bell+Vector2.Up*39,19,pale,true,1,132,true);
        TextAt("Königsbrücke",At(new V(Citadel.Water,-8.7f)),16,pale,true,1,131,true);
        TextAt("Mühlgraben",At(new V(Citadel.Water,30)),16,pale,true,1,139,true);
        if(siege!=null)
        {
            if(siege.Bell!=null)DrawArc(bell,26,0,Tau,39,rose,3.8f,true);
            if((siege.Open&Access.Gate)==0)
            {
                var axle=Plot(Siege.Cart(siege.Ram));
                DrawRect(new(axle-new Vector2(11,7),new Vector2(22,14)),ink);
                DrawRect(new(axle-new Vector2(8,4),new Vector2(16,8)),gold);
                TextAt("Rammbock",axle+Vector2.Down*24,15,pale,true,1,112,true);
            }
        }
        if(!Game.InMatch)
        {
            var entrance=At(Citadel.Door);
            Diamond(entrance,11,muted);
            TextAt("Zurück zum Grat",entrance+Vector2.Up*26,16,pale,false,1,157,true);
        }
        if(view.You.Data.Memories.Contains(Province.Memory(Site.Weir)))Diamond(At(Citadel.Hidden),7,aqua);
    }
}
