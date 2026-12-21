#nullable enable
using System;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.World;
[Flags] public enum Access:byte { None=0, Gate=1, Locks=2, All=Gate|Locks }

// The walkable plan also serves the peacetime visit. The two copies never
// share a floor or sight lines, even during a simultaneous practice match.
public static class Citadel
{
    public const float Water=-37, Gate=-23, Stream=23.5f, Ford=5.52f, Width=76, Height=35;
    public static readonly V Peace=new(0,540);
    public static readonly V Door=new(-64,0),North=new(1,-19),South=new(1,19),Bell=new(36,0),
        Upper=new(-51,-18),Lower=new(-51,18),Hidden=new(-28.5f,28.67f);
    public static V Beacon(int index)=>index==0?North:South;
    public static V Windlass(int index)=>index==0?Upper:Lower;
    public static V Origin(V p)=>p.Y>462?Peace:War.Center;
    public static V Offset(V p)=>p-Origin(p);
    public static V Local(float x,float y)=>Peace+new V(x,y);
    public static V Tower(int i)=>Beacon(i)+new V(2.93f,-3.16f);
    public static readonly Barrier[] Homes=[
        new(new(-62,-11.75f),new(3.21f,3.04f)),new(new(-64,13.55f),new(3.57f,3.35f)),
        new(new(16,-9.6f),new(3.2f,3.46f)),new(new(23,9.5f),new(3.49f,3.23f)),
        new(new(51,-19.5f),new(4.21f,3.29f)),new(new(51,19.5f),new(4.28f,3.29f))];
    public static bool Rampart(V q,Access doors)
    {
        if(Abs(q.X-Gate)>1.24f)return false;
        if(Abs(q.Y)<=5.69f)return (doors&Access.Gate)==0;
        if(Abs(Abs(q.Y)-Stream)<=4.17f)return (doors&Access.Locks)==0;
        return true;
    }
    public static bool Current(V q)=>Abs(q.X-Water)<Ford && Abs(q.Y)>6.27f && Abs(Abs(q.Y)-Stream)>4.29f;
    public static bool Solid(V q,Access doors)
    {
        if(Rampart(q,doors))return true;
        if(V.DistanceSquared(q,Tower(0))<1.78f*1.78f || V.DistanceSquared(q,Tower(1))<1.78f*1.78f)return true;
        if(V.DistanceSquared(q,Bell+new V(0,-5.27f))<2.8f*2.8f)return true;
        foreach(var b in Homes)if(b.Contains(q))return true;
        return false;
    }
    public static bool Floor(V q,Access doors)=>Abs(q.X)<=Width && Abs(q.Y)<=Height && !Current(q) && !Solid(q,doors);
    public static bool Clear(V a,V b,Access doors)
    {
        float gap=V.DistanceSquared(a,b);
        if(gap<.15f)return true;
        if(gap>230*230)return false;
        int n=(int)Ceiling(Sqrt(gap)*2.2f);
        for(int i=1;i<n;i++)if(Solid(V.Lerp(a,b,i/(float)n),doors))return false;
        return true;
    }
}

public sealed partial class Realm
{
    void TakePass(Player p,Request r,LandmarkAction site,long previous)
    {
        if(r.Verb==Verb.Visit){p.Preview=r.Id;p.PreviewUntil=Time+660;return;}
        if(r.Verb!=Verb.Accept || previous!=r.Id || p.PreviewUntil<=Time || p.InBattle ||
            InFurnace(p) || p.Bot || !Peace(p))return;
        V goal=Province.Destination(site.Id);
        if(!Province.Open(goal) || goal.Y<120 && !Landing(goal))return;
        var helper=Follower(p);
        if(helper is {Online:true} && helper.Body.Alive && !Peace(helper))
        {p.Say(Time,"Deine Begleitung ist noch unterwegs");return;}
        void Passage(Player guest,V at)
        {
            var u=guest.Body;
            Sim.Purge(u);u.At=u.Prev=at;u.Input=default;u.Queue=null;u.LinkEnd=0;
            guest.Casting=null;guest.Gesture=Gesture.None;guest.Trail.Clear();
            guest.EscortEnd=guest.RouteEnd=0;guest.Wind=guest.RouteHelp=0;
            guest.Preview=0;
            if(guest.Choir!=0)StopSinging(guest);
        }
        Passage(p,goal);
        if(helper is {Online:true})Passage(helper,goal+new V(0,1.67f));
        if(goal.Y>462)p.Data.Memories.Add("Die Hohe Pforte");
        p.Say(Time,goal.Y>462?"Grauwacht   ·   Alle Zugänge sind geöffnet":"Zurück am Schiefergrat");
        Change("pass",p.Data.Id);
    }
}
