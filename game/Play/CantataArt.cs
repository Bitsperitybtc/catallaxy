using System;
using Catallaxy.World;
using Godot;
using static System.MathF;
using V=System.Numerics.Vector2;
using static Catallaxy.Play.Strokes;

namespace Catallaxy.Play;
internal sealed partial class SpellArt
{
    static readonly Color coral=new("ff637c"),honey=new("ffa92c"),pearl=new("fff0b8"),
        lagoon=new("33fbdc"),azalea=new("ee50bd"),iris=new("7e65f9"),garnet=new("ce2646");
    static float AnchorHeight(int age)=>1.13f+.151f*Sin(age*.081f)+.91f*(1-Mathf.SmoothStep(0,8,age));
    static Vector3 Compass(float phase)=>new(Cos(phase),0,Sin(phase));

    void Window(Vector3 center,Vector3 across,Vector3 rise,float r,float phase,Color hue,float opacity)
    {
        if(r<.012f || opacity<.01f)return;
        Vector3 full=across*Cos(phase)+rise*Sin(phase),axis=rise*Cos(phase)-across*Sin(phase);
        ink.Put(Nib.Rosette,center-axis*r,center+axis*r,default,full*(2*r),hue,opacity);
    }

    void Magnolia(Vector3 at,float r,float open,float phase,Color color,float alpha,bool sparse)
    {
        int n=sparse?5:9;
        float half=.46f+.54f*open;
        for(int i=0;i<n;i++)
        {
            float a=phase+i*Tau/n;var dir=Compass(a);
            var arc=dir.Cross(loft);
            var end=at+dir*r*(.31f+.69f*open)+loft*r*(.78f-.73f*open);
            var curl=(loft*.26f-dir*.104f+arc*.147f)*r;
            ink.Put(Nib.Petal,at+dir*.071f,end,curl,arc*(r*half*.72f),i%2==0?color:honey,alpha);
            if(sparse)continue;
            var inner=Compass(a+.36f);
            ink.Put(Nib.Petal,at,at+inner*(r*.54f*half)+loft*(.23f+.29f*(1-open))*r,
                loft*r*.125f,inner.Cross(loft)*r*.39f,pearl,alpha*.95f);
        }
        Glint(at+loft*.294f,r*.512f+.31f,pearl,alpha);
    }

    void Cantata(Playfield game)
    {
        var sim=game.Sim;int now=sim.Now;var user=game.Hero;
        bool low=game.Config.Reduced;
        bool crowd=game.InMatch && game.View?.People.Arena?.Fort is {Small:false};
        foreach(var u in sim.Actors)
        {
            if(u.Kind!=Kind.Sera || !u.Alive || !game.Figures.TryGetValue(u.Id,out var model) ||
               !model.Parent.Visible || model.Body==null || V.DistanceSquared(user.At,u.At)>27*27)continue;
            bool danger=sim.Enemies(user,u);
            bool spare=low || crowd && u!=user;
            PlayStaves(model,u,now,danger,spare);
            if(u.Action.Slot==Slot.R)Ascend(u,now,danger,spare);
        }
        foreach(var s in sim.Shots)
        {
            if(s.Kind!=ShotKind.Bell || !sim.Live(s.Owner,out var owner) || owner.Kind!=Kind.Sera ||
                V.DistanceSquared(user.At,s.At)>27*27)continue;
            Harmonic(s,now,sim.Enemies(user,owner),low || crowd && owner!=user);
        }
        foreach(var field in sim.Fields)
        {
            if(!field.Active(now) || !sim.Live(field.Owner,out var owner) || owner.Kind!=Kind.Sera ||
                V.DistanceSquared(user.At,field.A)>29*29)continue;
            SongField(field,owner,now,sim.Enemies(user,owner),low || crowd && owner!=user);
        }
        foreach(var e in game.Feedback)
        {
            if(sim.At(e.Actor) is not {Kind:Kind.Sera} singer || V.DistanceSquared(e.At,user.At)>28*28)continue;
            ChorusFlash(e,singer,now,singer.Side!=user.Side,low || crowd && singer!=user);
        }
    }

    void SongMarks(Playfield game)
    {
        var sim=game.Sim;int t=sim.Now;
        bool low=game.Config.Reduced;
        foreach(var u in sim.Actors)
        {
            var a=u.Action;
            if(u.Kind!=Kind.Sera || !u.Alive || a.Ready || V.DistanceSquared(u.At,game.Hero.At)>30*30 ||
               !game.Figures.TryGetValue(u.Id,out var model) || !model.Parent.Visible)continue;
            bool foe=sim.Enemies(game.Hero,u);
            float k=u==game.Hero || foe?.91f:.44f;
            float phase=(t-a.Start)/(float)Max(1,a.Impact-a.Start);
            Color lit=foe?roseFire:a.Charge==2?electrum:lagoon;
            if(a.Slot==Slot.R)
            {
                int pulse=Battle.NextPulse(u,t);
                if(pulse==0)continue;
                int length=pulse==a.Impact?pulse-a.Start:Battle.ChorusInterval(u);
                phase=1-(pulse-t)/(float)length;
                var point=u.Build.C==4?u.At:a.Goal;
                float r=u.Build.C==4?3.12f:4.78f;
                Trace(Reach.Circle(point,r),phase,foe,foe?roseFire:u.StrongBeat==pulse?electrum:lagoon,k,false,low);
                if(u.Build.B==4)Trace(Reach.Circle(point,2.13f),phase,foe,foe?roseFire:iris,k*.91f,false,low);
                continue;
            }
            if(a.Landed || a.Impact<=t)continue;
            switch(a.Slot)
            {
                case Slot.W:
                    Trace(Reach.Circle(a.Goal,Battle.FlowerRadius),phase,foe,foe?roseFire:lagoon,k,false,low);
                    break;
                case Slot.E:
                    var area=a.Step==ActionStep.Follow?new Reach(a.Origin,a.Goal,Battle.BellWidth):Reach.Circle(a.Goal,1.86f);
                    Trace(area,phase,foe,lit,k,false,low);
                    break;
                case Slot.Q:
                    var dir=V.DistanceSquared(a.Goal,a.Origin)>1?Battle.Normal(a.Goal-u.At,a.Direction):a.Direction;
                    var path=sim.FlightPath(u.At,dir,Battle.NoteSpeed,Battle.NoteReach,.93f);
                    Trace(path,phase,foe,lit,k*.68f,true,low);
                    if(sim.Owned(u,FieldKind.Echo) is Field echo && V.DistanceSquared(echo.A,u.At)<=169 &&
                       sim.Ground.Visible(echo.A,u.At))
                    {
                        var canon=sim.FlightPath(echo.A,Battle.Normal(a.Goal-echo.A,dir),Battle.NoteSpeed,Battle.NoteReach,.71f);
                        Trace(canon,phase,foe,foe?roseFire:iris,k*.68f,true,low);
                    }
                    break;
            }
        }
        foreach(var f in sim.Fields)
        {
            if(!f.Active(t) || !sim.Live(f.Owner,out var singer) || singer.Kind!=Kind.Sera ||
               V.DistanceSquared(f.A,game.Hero.At)>30*30)continue;
            bool foe=sim.Enemies(game.Hero,singer);
            if(f.Kind==FieldKind.Blossom)
                Trace(Reach.Circle(f.A,f.Radius),1-(f.End-t)/(float)Battle.FlowerLife,foe,
                    foe?roseFire:lagoon,singer==game.Hero || foe?.74f:.35f,false,true);
            if(f.Kind==FieldKind.Refrain)
                Trace(Reach.Circle(f.A,f.Radius),(t-f.Born)/187f,foe,foe?roseFire:coral,.7f,false,true);
        }
    }
}
