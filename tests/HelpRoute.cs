#nullable enable
using System;
using System.Linq;
using System.Threading;
using Catallaxy.World;
using V=System.Numerics.Vector2;

internal static partial class Checks
{
    // Each run starts with two ungrouped profiles and a short route. Beyond
    // seeding the scenario, actions and assertions only use independent sockets.
    sealed class RoutePair:IDisposable
    {
        readonly Archive store=new(":memory:");
        readonly Host landlord;
        readonly Client owner,visitor;
        int message;
        public Snapshot Author=>owner.Latest!;
        public Snapshot Guest=>visitor.Latest!;
        public readonly V Origin;
        public readonly Service Type;
        public readonly int Slot;
        public readonly string Name;
        public Offer? Gift=>Guest.People.Offers.FirstOrDefault(x=>x.Kind==Type && x.Owner==Author.Me.Id);
        public RoutePair(Service kind,V origin,V visitorOffset=default,int health=850,Action<Realm>? setup=null)
        {
            Type=kind;Slot=(int)kind%3;Origin=origin;
            var role=(Kind)((int)kind/3);
            var data=store.Read();
            var visitors=Identity();var helper=Identity();
            data.Heroes[helper]=new(){Id=data.Id(),Name="Klee",Kind=role,Health=900,Position=origin,Experience=720,
                Learned=63,WorldSkills=7,Visited=[Stone.Town,Stone.Meadow,Stone.Pines]};
            data.Heroes[visitors]=new(){Id=data.Id(),Name="Amsel",Kind=Kind.Kael,Health=health,
                Position=origin+(visitorOffset==default?new V(.17f,1.66f):visitorOffset),Visited=[Stone.Town,Stone.Meadow,Stone.Pines]};
            store.Save(data,[]);
            var realm=new Realm(store);
            setup?.Invoke(realm);
            Name=Catalog.Get(role).Travel[Slot].Name;
            landlord=new Host(realm,0);
            owner=new Client(landlord.Port,new(Wire.Version,helper,"Klee",role));
            visitor=new Client(landlord.Port,new(Wire.Version,visitors,"Amsel",Kind.Kael));
            WaitFor(()=>owner.Latest!=null && visitor.Latest!=null && Author.People.Players.Length==2,"joined");
            Test(Guest.People.Players.All(x=>x.Group==-1 && !x.Bot) && Author.You.Id!=Guest.You.Id,"two strangers");
        }
        public void Step()
        {
            landlord.Step();
            if(landlord.World.Time%3==0)
            {
                // Before both handshakes the loopback threads may still be
                // scheduling the two Login frames. Do not fast-forward 180
                // empty ticks before the first read continuation can run.
                if(landlord.World.Connected<2)
                {
                    owner.Pump();visitor.Pump();
                    Test(!owner.Closed && !visitor.Closed && landlord.Rejected==0,"login "+Name);
                    Thread.Sleep(1);return;
                }
                bool da=false,db=false;
                bool success=SpinWait.SpinUntil(()=>{
                    da|=owner.Pump();db|=visitor.Pump();
                    return da && db;
                },750);
                Test(success && !owner.Closed && !visitor.Closed,"loopback frame delivery "+Name);
            }
        }
        public void Steps(int count){for(int i=0;i<count;i++)Step();}
        public void WaitFor(Func<bool> ready,string verb,int timeout=180)
        {
            for(int i=0;i<timeout;i++){Step();if(ready())return;}
            throw new InvalidOperationException($"{Name} {verb} failed t={landlord.World.Time}  {owner.Latest?.You.Hint} / {visitor.Latest?.You.Hint}");
        }
        public void Command(bool provider,Request q,V walk=default)
        {
            var c=provider?owner:visitor;
            c.Push(new(new(walk,q.Aim,Number:++message),q));
            WaitFor(()=>c.Latest!.You.Ack==message,q.Verb.ToString(),56);
        }
        public void Open(V aim=default,long id=0)
        {
            Command(true,new(Verb.Service,id,Slot,aim==default?Origin+V.UnitX*17:aim));
            WaitFor(()=>Gift!=null,"appeared");
            Test(Author.People.Offers.Any(x=>x.Id==Gift!.Id),"shared id");
        }
        public void DeclineThenAccept(int index=0,Loadout build=default)
        {
            long id=Gift!.Id;
            Command(false,new(Verb.Inspect,id));
            Test(Guest.You.Preview==id,"explicit preview "+Name);
            int seats=Gift!.Places;
            Command(false,new(Verb.Decline));
            Test(Guest.You.Preview==0 && Gift!.Places==seats,"declined");
            Command(false,new(Verb.Accept,id,index,Build:build));
            Test(Gift!.Places==seats,"no consent after decline");
            Command(false,new(Verb.Inspect,id));
            Command(false,new(Verb.Accept,id,index,Build:build));
            Test(Guest.You.Preview==0,"preview closed");
        }
        public void Dispose()
        {
            Console.WriteLine($"PAIR {Name,-20} {Type,-11} packets={owner.Packets}/{visitor.Packets}  {Guest.You.Hint}");
            owner.Dispose();visitor.Dispose();landlord.Dispose();store.Dispose();
        }
    }

    public static void Strangers()
    {
        var anchor=Province.OnRoad(88,5.5f);
        using(var p=new RoutePair(Service.Sharpen,anchor))
        {
            p.Open();p.DeclineThenAccept();Test(p.Guest.Me.Split,"split");
            p.Command(false,new(Verb.DropEffect));Test(!p.Guest.Me.Split,"remove");
        }
        using(var p=new RoutePair(Service.Guide,anchor,new(-3.7f,0)))
        {
            p.Open();p.DeclineThenAccept();
            p.Command(false,default,V.UnitX);Test(p.Guest.You.EscortEnd>0 && p.Guest.Me.TravelBoost>1,"escort");
        }
        using(var p=new RoutePair(Service.Span,Province.Crossings[0].Left))
        {
            p.Open();p.DeclineThenAccept();
            p.Steps(100);Test(p.Guest.Me.At==Province.Crossings[0].Right,"crossing");
        }
        using(var p=new RoutePair(Service.Portal,anchor))
        {
            p.Open();p.DeclineThenAccept();Test(p.Guest.Me.At==default && p.Gift!.Places==4,"one passenger");
        }
        using(var p=new RoutePair(Service.Anchor,anchor))
        {
            p.Open();p.DeclineThenAccept();
            Test(p.Guest.You.AnchorEnd>p.Guest.Sim.Now && p.Guest.You.ReturnTo==anchor,"anchor");
            p.Command(true,new(Verb.Service));
            p.WaitFor(()=>p.Guest.People.Offers.Any(o=>o.Kind==Service.Portal),"second skill",160);
            var arch=p.Guest.People.Offers.Single(o=>o.Kind==Service.Portal);
            p.Command(false,new(Verb.Inspect,arch.Id));p.Command(false,new(Verb.Accept,arch.Id));
            Test(p.Guest.Me.At==V.Zero,"portal first");
            p.Command(false,new(Verb.Inspect,-1));p.Command(false,new(Verb.Accept,-1));
            Test(p.Guest.Me.At==anchor && p.Guest.You.AnchorEnd==0,"anchor consumed once");
        }
        using(var p=new RoutePair(Service.Route,anchor))
        {
            p.Open(id:(int)Stone.Pines);p.DeclineThenAccept();
            Test(p.Guest.You.RouteEnd>p.Guest.Sim.Now && p.Guest.You.Route==Province.Place(Stone.Pines).At,"compass");
        }
        using(var p=new RoutePair(Service.Scout,anchor,setup:w=>w.PlaceBeast(Kind.Moss,new(96,11),true).Patrol=new(4,-.23f)))
        {
            p.Open();p.DeclineThenAccept();
            Test(p.Guest.You.RouteHelp==p.Gift!.Id && p.Gift.Trail.Count==17,"patrol");
        }
        using(var p=new RoutePair(Service.Track,anchor))
        {
            p.Open();
            for(int i=0;i<16;i++)p.Command(true,default,V.UnitX);
            p.DeclineThenAccept();
            Test(p.Guest.You.RouteHelp==p.Gift!.Id && p.Gift.Trail.Count>4,"star route");
        }
        using(var p=new RoutePair(Service.Wind,anchor,new(.1f,.6f)))
        {
            p.Open();p.DeclineThenAccept();p.Command(false,default,V.UnitX);
            Test(p.Guest.You.Wind==p.Gift!.Id && p.Guest.Me.TravelBoost>1,"voluntary wind");
        }
        using(var p=new RoutePair(Service.Revive,anchor,health:0))
        {
            p.Open(p.Guest.Me.At);p.DeclineThenAccept();
            Test(p.Guest.Me.Alive && p.Guest.Me.Hp>=p.Guest.Me.MaxHp/2,"revive");
        }
        using(var p=new RoutePair(Service.Chorus,new(-4.3f,-1.7f),new(-6.8f,0),174))
        {
            p.Open();p.DeclineThenAccept(2);
            p.Steps(187);
            var band=p.Guest.People.Players;
            Test(band.All(x=>x.Choir==p.Gift!.Id && x.Beat%Realm.Bar==0) && band.Sum(x=>x.Part)==2 &&
                p.Guest.Me.Hp>760,"shared beat across river");
            p.Command(false,new(Verb.Voices,Index:-2));
            Test(p.Author.People.Players.Single(x=>x.Id==p.Guest.You.Id).Choir==0,"opt out");
        }
        using(var p=new RoutePair(Service.Bless,anchor))
        {
            p.Open();p.DeclineThenAccept();Test(p.Guest.You.Data.Blessing>p.Guest.Sim.Now,"blessing");
        }
        using(var p=new RoutePair(Service.Sharpen,anchor,new(4.17f,0)))
        {
            p.Open();p.Command(false,new(Verb.Inspect,p.Gift!.Id));
            Test(p.Guest.You.Preview==0 && !p.Guest.Me.Split,"refuse out of range");
        }
        HavenPairs();
        TrailPairs();
        Console.WriteLine("HELP_OK 24/24 · eight classes · independent sockets");
    }
}
