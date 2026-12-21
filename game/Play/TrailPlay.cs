using System;
using System.Linq;
using Catallaxy.World;
using Godot;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;
internal partial class Playfield
{
    Unit? trackedOtter;
    void BeginTrail()
    {
        theatre=new(":memory:");show=new Realm(theatre);
        subject=show.Enter(Guid.NewGuid().ToString("N"),"Fenna",Kind.Fenna);
        friend=show.Enter(Guid.NewGuid().ToString("N"),"Tamo",Kind.Tamo);
        Sim=show.Sim;Hero=subject.Body;Demo=true;
        Hero.At=Hero.Prev=new(91.37f,1.96f);Hero.Face=new(.53f,.85f);
        friend.Body.At=friend.Body.Prev=new(89.14f,2.38f);friend.Body.Face=V.UnitX;
        foreach(var p in new[]{subject,friend})
        {
            p.Data.Experience=720;p.Data.WorldSkills=7;p.Data.Learned=63;
            p.Data.Build=p.Body.Build=Loadout.Template(2);
            p.Data.Pages.Add(Loadout.Template(1));p.Data.Pages.Add(Loadout.Template(0));
        }
        trackedOtter=show.PlaceBeast(Kind.Otter,new(101.6f,.87f));
        show.PlaceBeast(Kind.Otter,new(103.2f,-1.62f));
        show.PlaceBeast(Kind.Root,new(114,8.1f),true);
        Land=new Landscape(this);reelFrame=Wire.Inspect(show,subject);
        Land.Visit(Hero.At,0);Present(true);
    }

    void TrailPlay()
    {
        var w=show!;var me=subject!;var partner=friend!;
        void Act(Player p,Verb verb,long id=0,int slot=0,V aim=default,Loadout sheet=default,V move=default)
            =>w.Submit(p,new(new(move,aim,Number:Clock),new(verb,id,slot,aim,sheet)));
        Offer Get(Service q)=>w.Offers.First(v=>v.Kind==q);
        void Ask(Service q)
        {
            Inspecting=Get(q).Id;Act(me,Verb.Inspect,Inspecting);Open(Layer.Dialog);
        }
        void Agree(int slot=0,Loadout kit=default)
        {
            Act(me,Verb.Accept,Inspecting,slot,sheet:kit);Open(Layer.Game);Inspecting=0;
        }
        switch(Clock)
        {
            case 23:Act(partner,Verb.Service);break;
            case 121:Ask(Service.Brew);break;
            case 245:Agree();break;
            case 282:Act(partner,Verb.Service,slot:1);break;
            case 394:Ask(Service.Rebuild);break;
            case 521:Agree(kit:Loadout.Template(0));break;
            case 576:Act(partner,Verb.Service,slot:2,aim:trackedOtter!.At);break;
            case 675:Act(me,Verb.Inspect,Get(Service.Explore).Id);break;
            case 695:Act(me,Verb.Accept,Get(Service.Explore).Id);break;
            case 927:OpenServices=true;Open(Layer.Dialog);break;
            case 1010:OpenServices=false;Open(Layer.Game);Act(me,Verb.Service,(int)Kind.Otter);break;
            case 1102:Act(me,Verb.Inspect,Get(Service.Hunt).Id);break;
            case 1117:Act(me,Verb.Accept,Get(Service.Hunt).Id);break;
            case 1284:Act(me,Verb.Service,slot:2,aim:trackedOtter!.At);break;
            case 1377:Act(partner,Verb.Inspect,Get(Service.Study).Id);break;
            case 1397:Act(partner,Verb.Accept,Get(Service.Study).Id);break;
            case 1825:Act(me,Verb.Service,slot:1,aim:trackedOtter!.At);break;
            case 1917:Act(partner,Verb.Inspect,Get(Service.Lure).Id);break;
            case 1946:Act(partner,Verb.Accept,Get(Service.Lure).Id);break;
        }
        if(Clock is >=1190 and <=1232)
        {
            Act(me,Verb.None,move:new V(1,.17f));
            Act(partner,Verb.None,move:new V(1,-.027f));
        }
        if(Clock>=2097 && trackedOtter!.Alive)
        {
            var cmd=Tactics.Fight(Sim,Hero,trackedOtter);
            w.Submit(me,new(cmd with {Number=Clock}));
        }
        w.Step();reelFrame=Wire.Inspect(w,me);
        if(Clock is 99 or 165 or 364 or 447 or 779 or 899 or 963 or 1152 or 1491 or 1591 or 2010 or 2112)
            Snap("Werkzeug-"+Clock);
        Land!.Visit(Hero.At,Time);Present(false);
        if(Clock==899 && (Get(Service.Explore).Sightings?.Count!=3 || me.Data.BrewUntil<=w.Time || Hero.Build!=Loadout.Template(0)) ||
           Clock==1152 && me.RouteEnd<=w.Time || Clock==1491 && !Get(Service.Study).Triggered ||
           Clock==2010 && trackedOtter!.At.X>99)
        {GD.PrintErr("TRAIL FAILED ",Clock," ",trackedOtter!.At," ",me.Hint," ",partner.Hint);GetTree().Quit(1);return;}
        if(Clock>=2290)
        {
            if(trackedOtter!.Alive || me.Data.BrewUntil>0)
            {GD.PrintErr("FIGHT FAILED ",trackedOtter.Hp," ",me.Hint);GetTree().Quit(1);return;}
            GD.Print($"TRAIL_OK t={Clock} hero={Hero.At} kit={Hero.Build} hunt={me.Data.Bestiary[Kind.Otter].Kills}");
            CloseGame();
        }
    }
}
