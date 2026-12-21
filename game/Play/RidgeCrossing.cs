using System;
using System.Linq;
using Godot;
using Catallaxy.World;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;

internal partial class Playfield
{
    // A private world with ordinary input, services and movement. Only the
    // opening positions, discoveries and decisions of the two bots are set up.
    Player[]? crossingClass;
    int sidePath,userPath,travelTime,boosted;
    bool scriptedBridge,declines;
    internal bool LookingForBridge=>crossingClass!=null;
    static readonly SpanSite Gap=Province.Crossings[2];
    static readonly V[] Bend=[
        new(799.63f,Province.Trail(804)+2.36f),new(808.37f,Province.Trail(804)+2.36f),Gap.Right];
    void BridgeLesson()
    {
        theatre=new(":memory:");
        var state=theatre.Read();state.Tick=Options.Number("--season",3330);theatre.Save(state,[]);
        show=new Realm(theatre);show.SeedProvince();
        scriptedBridge=Options.Has("--march") || Movie;
        declines=Options.Has("--foot");
        Demo=scriptedBridge;OnlineMode=true;
        var kind=Options.Has("--hero")?Options.Hero:Kind.Liora;
        if(!Catalog.Playable(kind))kind=Kind.Liora;
        Player Put(Kind hero,V offset,bool bot)
        {
            var p=show.Enter(Guid.NewGuid().ToString("N"),hero+(bot?" Bot":""),hero);
            p.Body.At=p.Body.Prev=Gap.Left+offset;
            p.Body.Face=V.UnitX;
            p.Data.WorldSkills=7;p.Data.Experience=720;p.Data.Learned=63;
            p.Data.Home=Stone.Quarry;p.Data.Visited.Add(Stone.Quarry);
            p.Body.Build=p.Data.Build=Loadout.Template(0);
            return p;
        }
        subject=Put(kind,new(-14.9f,1.34f),false);
        subject.Say(show.Time,"Schieferbruch   ·   "+Pad.Keys.Label(Button.Use)+" prüft Kaels Geleit",144);
        crossingClass=[Put(Kind.Kael,new(-13.15f,-.06f),true),Put(Kind.Sera,new(-14.64f,-1.92f),true)];
        Sim=show.Sim;Hero=subject.Body;
        Lens.Size=Options.Has("--close")?12.5f:23;
        Land=new Landscape(this);reelFrame=Wire.Inspect(show,subject);
        LastLevel=subject.Data.Level;
        ui.Versus=subject.Data.Versus;
        Land.Visit(Hero.At,Time);Present(true);
    }
    static V Toward(V from,V to)=>V.DistanceSquared(from,to)<.012f?default:to-from;
    static V Hike(V from,ref int leg)
    {
        while(leg<Bend.Length && V.DistanceSquared(from,Bend[leg])<.009f)leg++;
        return leg<Bend.Length?Bend[leg]-from:default;
    }
    void CrossingFriends(Realm w)
    {
        var kael=crossingClass![0];var sera=crossingClass[1];
        var open=w.Offers.FirstOrDefault(o=>o.Kind==Service.Span && o.Owner==kael.Body.Id);
        long offer=open?.Id??0;
        Request signal=Clock switch {
            8=>new(Verb.Service,Index:1),
            309=>new(Verb.Service,Index:2),
            462=>new(Verb.Inspect,offer),
            492=>new(Verb.Accept,offer),
            653=>new(Verb.Emote,Index:(int)Gesture.Wave),
            _=>default};
        V forward=Clock is >=79 and <300?Toward(kael.Body.At,Gap.Left):
            Clock is >=585 and <640?Toward(kael.Body.At,Gap.Right+new V(1.78f,.98f)):default;
        if(Clock>2220 && open==null && V.DistanceSquared(kael.Body.At,Gap.Right)<8 &&
            kael.Casting==null && Clock%120==0)signal=new(Verb.Service,Index:2);
        V face=forward==default?(Clock>=580?Gap.Left:Gap.Right):kael.Body.At+forward;
        w.Submit(kael,new(new(forward,face,Number:Clock),signal));
        Request word=Clock switch {
            369=>new(Verb.Inspect,offer),404=>new(Verb.Decline),
            801=>new(Verb.Emote,Index:(int)Gesture.Point),_=>default};
        V walk=Clock is >=144 and <363?Toward(sera.Body.At,Gap.Left+new V(-.23f,-2.19f)):
            Clock>=450?Hike(sera.Body.At,ref sidePath):default;
        if(sidePath==3 && Clock>=450 && Clock<795)walk=Toward(sera.Body.At,Gap.Right+new V(.77f,-1.85f));
        var look=walk==default?(Clock<730?Gap.Right:Gap.Left):sera.Body.At+walk;
        w.Submit(sera,new(new(walk,look,Number:Clock),word));
    }

    Order ShowTheWay(Order cmd)
    {
        // Use the ordinary menu buttons, including the return preview.
        void Pick(float x,float y)
        {
            var point=new Vector2(x,y);
            Pointer=point;
            ui.Click(Pointer);
        }
        switch(Clock)
        {
            case 80:case 380:case 769:Use();break;
            case 109:case 405:case 798:Pick(723,256);break;
            case 168:case 867:Pick(840,567);break;
            case 450:Pick(declines?552:840,567);break;
        }
        V move=Clock is >=178 and <368?Toward(Hero.At,Gap.Left+new V(-.9f,1.69f)):default;
        if(Clock is >=451 and <766 && declines)
        {
            move=Hike(Hero.At,ref userPath);
            if(userPath==3)move=Toward(Hero.At,Gap.Right+new V(-.156f,1.45f));
        }
        V facing=move!=default?Hero.At+move:Clock<557?Gap.Right:Clock<925?Gap.Left:Gap.Right;
        return new(move,facing,Number:cmd.Number);
    }

    void BridgeStep()
    {
        var w=show!;
        CrossingFriends(w);
        var order=ReadOrder();
        if(scriptedBridge)order=ShowTheWay(order);
        if(Outgoing.Verb!=Verb.None)
        {
            order=order with {Move=default,Attack=false};
            if(Inspecting!=0)ActiveRequest=order.Number;
            if(Options.Has("--trace") || scriptedBridge)
                GD.Print($"ANFRAGE t={Clock} {Outgoing.Verb} {Outgoing.Id} {Hero.At} {Pad.Panel}");
        }
        w.Submit(subject!,new(order,Outgoing));
        Outgoing=default;
        w.Step();
        reelFrame=Wire.Inspect(w,subject!);
        Land!.SetupArena(View!.People.Arena?.Mode??WarMode.Peace);
        Land.Visit(Hero.At,Time);
        Land.Lesson(View.You.Trial,Time);
        ServiceReply(reelFrame);
        Present(false);
        if(!scriptedBridge)return;
        if(Hero.TravelBoost>1.2f)boosted++;
        if(subject!.Crossing!=null)travelTime++;
        if(Clock is 29 or 65 or 120 or 172 or 225 or 283 or 312 or 322 or 336 or 349 or 367 or 426 or
            456 or 487 or 506 or 522 or 547 or 611 or 708 or 813 or 896 or 913 or 963)
        {
            var bridge=w.Offers.FirstOrDefault(o=>o.Kind==Service.Span);
            var team=crossingClass!;
            GD.Print($"STEG {Clock} pos={Hero.At} {Pad.Panel} v={Inspecting} next={bridge?.Destination(Hero.At)} kael={team[0].Body.At} sera={team[1].Body.At} boost={boosted} trip={travelTime}");
            Snap("Steg-"+Clock);
        }
        if(Clock==1007)
        {
            bool correct=V.Distance(Hero.At,Gap.Left)<.01f && travelTime==(declines?87:174) &&
                boosted>60 && sidePath==3 && crossingClass![0].Body.At.X>810;
            GD.Print($"STEG_{(correct?"OK":"FEHLER")} {Hero.Kind} mode={(declines?"foot":"chain")} travel={travelTime} geleit={boosted} route={sidePath}");
            if(!correct)GetTree().Quit(1);else CloseGame();
        }
    }
}
