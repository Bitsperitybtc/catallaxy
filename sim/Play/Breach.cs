#nullable enable
using System;
using System.Linq;
using V=System.Numerics.Vector2;

namespace Catallaxy.World;

// Repeatable combat exercise at the closed west gate. Only the starting
// formation (including health and accumulated momentum) is staged. All
// spells, pets, projectiles and contacts have to go through the real fight.
public sealed class Breach
{
    readonly record struct Mark(Kind Kind,float X,float Y);
    static readonly Mark[] Marks=[
        new(Kind.Liora,-35.2f,0), new(Kind.Orren,-31.25f,.37f), new(Kind.Kael,-30,-3.69f),
        new(Kind.Sera,-34.2f,-4.59f), new(Kind.Fenna,-32,5.1f), new(Kind.Iven,-39,-2.36f),
        new(Kind.Tamo,-41.24f,1.3f), new(Kind.Nyra,-36.74f,4.38f),
        new(Kind.Liora,-43,-4.14f), new(Kind.Fenna,-44.75f,-1.23f), new(Kind.Nyra,-43,3.98f),
        new(Kind.Iven,-38.67f,2.4f), new(Kind.Orren,-36.8f,-2.65f), new(Kind.Sera,-44.51f,6.45f),
        new(Kind.Kael,-43.1f,0), new(Kind.Tamo,-40.64f,-5.24f),

        new(Kind.Iven,-25.72f,-3.67f), new(Kind.Iven,-25.72f,3.67f), new(Kind.Tamo,-25.62f,0),
        new(Kind.Nyra,-26.86f,-6.96f), new(Kind.Orren,-27.03f,6.14f), new(Kind.Kael,-30.46f,8.89f),
        new(Kind.Liora,-25.38f,-9.6f), new(Kind.Sera,-25.16f,10.36f), new(Kind.Nyra,-30.1f,-8.92f),
        new(Kind.Sera,-27.3f,-11.7f), new(Kind.Liora,-28.3f,9.95f), new(Kind.Kael,-29.4f,11.89f),
        new(Kind.Fenna,-29.68f,-12.1f), new(Kind.Orren,-30.91f,-6.55f),
        new(Kind.Fenna,-25.8f,13.2f), new(Kind.Tamo,-25.78f,-13.93f)];
    static readonly string[] Names=["Liora","Orren","Kael","Sera","Fenna","Nel","Karo","Lys","Fee","Kelan",
        "Yelle","Iris","Hagen","Idun","Rian","Tilo","Iven","Tess","Tamo","Nyra","Glen","Noa","Finja","Lou",
        "Ella","Casper","Alma","Faris","Len","Hans","Liv","Enna"];
    public readonly Realm World;
    public readonly Player[] Players=new Player[32];
    public int Frame {get;private set;}
    public const int Overlap=224,Strike=252,End=480;
    static V Point(float x,float y)=>War.Center+new V(x,y);
    public Breach(Archive storage)
    {
        World=new Realm(storage){SiegeLobbyTicks=3};
        for(int i=0;i<32;i++)
        {
            var p=Players[i]=World.Enter((23014+i).ToString("x32"),Names[i],Marks[i].Kind);
            World.Submit(p,new(new(default,default,Number:1),
                new(i%16==0?Verb.CreateGuild:Verb.JoinGuild,Text:i<16?"Distelfalken":"Wolkenschilde")));
        }
        World.Step();
        // Mixed kits retain the base R and have the same 7 point budget.
        for(int i=0;i<32;i++) World.Submit(Players[i],new(new(default,default,Number:2),
            new(Verb.JoinSiege,Index:i<16?War.West:War.East,Build:new(3,2,2,0,1))));
        World.Step();
        if(World.Match?.Entries.Count!=32)throw new InvalidOperationException("Aufstellung unvollständig");
        while(!World.Match.Launched)World.Step();
        for(int i=0;i<32;i++)
        {
            var u=Players[i].Body;
            var mark=Marks[i];
            var at=Point(mark.X,mark.Y);
            if(!World.Terrain.CanLand(u,at))throw new InvalidOperationException($"Platz {i} ist versperrt");
            u.At=u.Prev=at;u.Safe=0;
            if(u.Kind==Kind.Kael)u.Gauge=100;
            if(i is 1 or 2 or 3)u.Hp-=193;
            if(World.Sim.Follower(u) is {} pet)pet.At=pet.Prev=at;
        }
    }

    Order Input(int i)
    {
        var u=Players[i].Body;
        int n=Frame;
        float dir=i<16?1:-1;
        V aim=u.At+V.UnitX*5*dir,move=default;
        Slot key=Slot.None;
        int target=-1;
        void Select(int slot)
        {
            var other=Players[slot].Body;
            aim=other.At;target=other.Id;
        }
        if(i<5 || i is >=16 and <=19)
        {
            (int start,int other)=i switch {
                0=>(206,18), 1=>(209,18), 2=>(224,16), 3=>(198,2), 4=>(212,20),
                16=>(204,2), 17=>(204,4), 18=>(218,1), _=>(216,2)};
            Select(other);
            if(n==start)key=Slot.R;
            if(i is 16 or 17 && n is 71 or 133)
            {
                aim=Point(n==71?-34.71f:-26.27f,i==16?-3.67f:3.67f);key=Slot.W;
            }
            if(i==18 && n==127){aim=Point(-27.48f,-2.19f);key=Slot.W;}
            if(i==19 && n==91){aim=Point(-30.8f,-5.29f);key=Slot.W;}
            if(i==4 && n==118){aim=Point(-28.5f,3.6f);key=Slot.W;}
            if(i==2 && n is 267 or 296 or 326)key=Slot.Q;
            if(i==0 && n==350)key=Slot.Q;
            if(i is 16 or 17 && n==308+i%2*13)key=Slot.Q;
            if(i==19 && n==315)key=Slot.Q;
            if(i==0 && n is >=391 and <426)move=-V.UnitX;
        }
        else
        {
            int rank=i%16;
            int rise=16+rank*3;
            if(n>=rise && n<rise+20)move=i<16?V.UnitX:-V.UnitY*Math.Sign(Marks[i].Y);
            if(i is 5 or 11 or 15 or 22 or 26 or 31 && n==97+i%9*7)
            {
                Select(i<16?i==11?20:19:i==26?4:2);key=Slot.Q;
            }
            if(i==12 && n==258){Select(2);key=Slot.E;}
            if(i==20 && n==302){Select(4);key=Slot.W;}
            if(n>=278+rank*5 && n<324+rank*5)
            {
                Select(i<16?rank%2==0?16:17:rank%2==0?2:4);
                move=Battle.Normal(aim-u.At,V.UnitX*dir);
            }
            if(n==356+rank*3)
            {
                Select(i<16?rank%2==0?16:17:rank%2==0?2:4);key=Slot.Q;
            }
        }
        return new(move,aim,key,Number:n+2,Selected:target);
    }
    public void Next()
    {
        Frame++;
        for(int i=0;i<32;i++)World.Submit(Players[i],new(Input(i)));
        World.Step();
    }
    public Kind[] Charging()=>Players.Where(p=>p.Body.Action.Slot==Slot.R && p.Body.Action.Impact>World.Time)
        .Select(p=>p.Body.Kind).Distinct().Order().ToArray();
}
