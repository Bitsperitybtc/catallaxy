using System;
using Catallaxy.World;
using Godot;
using static Catallaxy.Geometry;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;
internal sealed partial class Landscape
{
    Node3D? whale;
    Critter? pilgrim;
    Unit? spirit;
    float climb;
    Vector3 riderView;

    void Carillons()
    {
        var g=new Geometry();
        for(int i=0;i<5;i++)
        {
            bool organ=i<3;
            var at=Clearing.Ground(organ?CloudSong.Stones[i]:CloudSong.Hollows[i-3]);
            float r=organ?2.14f:2.44f;
            for(int j=0;j<28;j++)
            {
                float angle=Tau*j/28;
                var dir=P(Sin(angle),0,Cos(angle));
                float a=angle+.209f;
                g.Quad(at+dir*(r-.117f),at+dir*r,at+P(Sin(a),0,Cos(a))*r,at+P(Sin(a),0,Cos(a))*(r-.117f),organ?bronze:feldspar,Vector3.Up);
                if(organ && j%4!=0 || !organ && (dir.X<-.57f || dir.Z>.42f))continue;
                var q=at+dir*(r+.18f);
                float y=organ?.21f:.361f+.27f*Cos(j);
                g.Ball(q,P(.31f,y,.34f),Tint(granite,.79f+.21f*Sin(j)),6,4);
                g.Ball(q+P(.037f,y*.78f,.017f),P(.284f,.113f,.316f),bleached,6,4);
            }
            if(!organ)continue;
            var center=at-P(0,0,1.52f);
            g.Pole(center,center+P(0,.27f,0),1.04f,.78f,granite,7);
            g.Pole(center+P(0,.27f,0),center+P(0,.33f,0),.81f,.81f,brass,7);
            for(int j=-2;j<3;j++)
            {
                var baseAt=center+P(.327f*j,.332f,.106f*Abs(j));
                float top=1.98f-.384f*Abs(j)+.19f*i;
                var high=baseAt+P(0,top,0);
                g.Pole(baseAt,high,.16f,.134f,verdigris,7);
                for(int l=1;l<4;l++)
                {
                    var q=baseAt.Lerp(high,l*.237f+Sin(j)*.131f);
                    g.Pole(q,q+P(0,.091f,0),.167f,.167f,bronze);
                }
                g.Pole(high,high+P(0,.24f,0),.124f,.045f,brass);
                g.Ball(high+P(0,.19f,0),P(.067f,.168f,.072f),paper,6,4);
            }
            for(int j=0;j<=i;j++)
                g.Box(center+P((j-i*.5f)*.299f,.86f,.296f),P(.152f,.171f,.065f),paper,0,PI*.25f);
        }
        g.Build(world).MaterialOverride=engraved;
    }

    void Above(V here,int now)
    {
        var song=world.View?.People.Whale;
        bool migration=song==null && here.Y<120;
        V trace=migration?CloudSong.Shadow(now):new V(-215,0);
        ground.SetShaderParameter("leviathan",new Vector2(trace.X,trace.Y));
        if(!CloudSong.Ridge(here) || song==null || song.Notes==0)
        {
            if(whale!=null)whale.Visible=false;
            return;
        }
        if(whale==null)
        {
            spirit=new Unit(0,Kind.Whale,1,default,default){Face=V.UnitY};
            whale=new Node3D();world.AddChild(whale);
            pilgrim=new Critter(whale,Kind.Whale);
        }
        whale.Visible=true;
        float age=song.Landed?now-song.Launch+CloudSong.Boarding:0;
        float departure=song.Landed?Math.Clamp((float)(now-song.Launch)/CloudSong.Ride,0,1):0;
        float circle=Sin(departure*PI);
        climb=circle*circle;
        float descend=Mathf.SmoothStep(0,197,age);
        var dock=Clearing.Ground(CloudSong.Bank)+P(.43f,0,-4.04f);
        Vector3 loop=P(7.23f*Sin(departure*Tau),4.25f*climb,-16.43f*climb);
        float glide=now*.0053f;
        var high=dock+P(Sin(glide)*8.34f-21+song.Notes*5.36f,1.45f+.606f*Cos(glide),-.53f+Cos(glide)*.61f);
        whale.Position=high.Lerp(dock,descend)+loop;
        float yaw=1.19f+.27f*Sin(glide*.82f);
        whale.Rotation=P(-Sin(departure*Tau)*.163f,Mathf.Lerp(yaw,1.19f,descend)+departure*Tau+.38f*climb+.43f*Sin(departure*Tau*2),-.21f*Sin(departure*Tau));
        whale.Scale=Vector3.One*Mathf.Lerp(.673f,1,descend);
        pilgrim!.Ascent=climb;pilgrim.Pose(spirit!,now,0,false);
        riderView=whale.Position+P(0,3.27f,-.61f);
        if(lowlands!=null && world.Riding)
        {
            float pan=9.9f+.173f*loop.X;
            lowlands.Position=lowlands.Position.Lerp(P(here.X-pan,-6.14f,Province.NorthernDrop(CloudSong.Bank.X)-31.7f),circle);
            lowlands.Scale=Vector3.One*(.55f+climb*.135f);
        }
    }

    internal Vector3 RiderCenter(Vector3 fallback)=>whale is {Visible:true}?riderView:fallback;
    internal void Seat(Puppet model,Unit passenger,CloudView? melody)
    {
        var group=melody?.Riders;
        int n=group==null?-1:Array.IndexOf(group,passenger.Id);
        if(n<0 || whale is not {Visible:true})
        {
            var lift=FootHeight(passenger.At);
            var surface=new Transform3D(Basis.Identity,Vector3.Up*lift);
            if(model.Parent.Transform!=surface)model.Parent.Transform=surface;
            return;
        }
        float x=group!.Length<2?0:n%2==0?-.58f:.58f;
        float z=group.Length<3?0:n%4<2?.578f:-.578f;
        var forward=Basis.FromEuler(P(0,whale.Rotation.Y-Atan2(passenger.Face.X,passenger.Face.Y),0));
        var seat=pilgrim!.Perch(x,z)+P(0,Max(0,n/4)*1.57f,0);
        model.Parent.Transform=new Transform3D(forward,seat-forward*Clearing.Ground(passenger.At));
    }
}

internal partial class Playfield
{
    internal bool Riding=>View?.People.Whale?.Riding(Hero.Id)==true;
    CloudWalk? walkCloud;
    int previousNote=-1,from;
    void BeginClouds()
    {
        theatre=new(":memory:");
        var state=theatre.Read();state.Tick=Options.Number("--season",1010);theatre.Save(state,[]);
        show=new Realm(theatre);show.SeedProvince();
        subject=show.Enter(Guid.NewGuid().ToString("N"),Options.Hero.ToString(),Options.Hero);
        Sim=show.Sim;Hero=subject.Body;Demo=true;
        Hero.At=Hero.Prev=new V(981,5);
        if(Options.Has("--shadow"))Hero.At=Hero.Prev=Province.Place(Stone.Town).At;
        walkCloud=new();
        Land=new Landscape(this);reelFrame=Wire.Inspect(show,subject);Land.Visit(Hero.At,Time);Present(true);
    }
    void Soar()
    {
        var w=show!;
        if(!Options.Has("--shadow"))
        {
            var cmd=walkCloud!.Decide(reelFrame!);
            w.Submit(subject!,new(cmd.Command with {Number=Clock},cmd.Request));
        }
        w.Step();reelFrame=Wire.Inspect(w,subject!);
        Land!.Visit(Hero.At,Time);Present(false);
        var frame=reelFrame.People.Whale;
        int stage=frame?.Flying(Time)==true?4:(frame?.Notes??0);
        if(previousNote!=stage){from=Clock;previousNote=stage;GD.Print($"CLOUD_STAGE {Clock} notes={stage}");}
        if(Clock-from is 11 or 69 or 121 or 223 or 349 or 406 or 469 or 550 or 672 or 831)
            Snap("Wal-"+stage+"-"+(Clock-from));
        if(Clock>=Options.Number("--length",4700) || walkCloud!.Done && Clock-from>37)
        {
            GD.Print($"CLOUD_MOVIE t={Clock} complete={walkCloud!.Done} EP={subject!.Data.Experience}");
            CloseGame();
        }
    }
}
