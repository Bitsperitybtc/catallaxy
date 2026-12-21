using System;
using System.Linq;
using Catallaxy.World;
using Godot;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;

internal partial class Playfield
{
    Unit? lurker;
    void BeginTent()
    {
        theatre=new(":memory:");show=new Realm(theatre);
        subject=show.Enter(Guid.NewGuid().ToString("N"),"Nyra",Kind.Nyra);
        friend=show.Enter(Guid.NewGuid().ToString("N"),"Orren",Kind.Orren);
        Sim=show.Sim;Hero=subject.Body;Demo=true;
        Hero.At=Hero.Prev=new(89.6f,2.1f);Hero.Face=-V.UnitX;
        friend.Body.At=friend.Body.Prev=new(87.16f,1.31f);
        foreach(var p in new[]{subject,friend})
        {
            p.Data.Experience=720;p.Data.WorldSkills=7;p.Data.Learned=63;
            p.Data.Build=p.Body.Build=Loadout.Template(0);
        }
        lurker=show.PlaceBeast(Kind.Root,new(103,3.8f));lurker.Burrow=true;
        Land=new Landscape(this);reelFrame=Wire.Inspect(show,subject);
        Land.Visit(Hero.At,0);Present(true);
    }

    void CampPlay()
    {
        var w=show!;var me=subject!;var guard=friend!;
        void SendAt(Player p,Verb verb,long id=0,int slot=0,V aim=default,V move=default)
            =>w.Submit(p,new(new(move,aim,Number:Clock),new(verb,id,slot,aim)));
        Offer Get(Service q)=>w.Offers.First(v=>v.Kind==q);
        switch(Clock)
        {
            case 19:SendAt(guard,Verb.Service);break;
            case 132:Inspecting=Get(Service.Camp).Id;SendAt(me,Verb.Inspect,Inspecting);Open(Layer.Dialog);break;
            case 257:SendAt(me,Verb.Accept,Inspecting);Open(Layer.Game);Inspecting=0;break;
            case 413:SendAt(me,Verb.Service,slot:1);break;
            case 504:SendAt(guard,Verb.Inspect,Get(Service.Reveal).Id);break;
            case 537:SendAt(guard,Verb.Accept,Get(Service.Reveal).Id);break;
            case 642:SendAt(me,Verb.Service,slot:2,aim:new V(102,-2.16f));break;
            case 738:SendAt(guard,Verb.Inspect,Get(Service.Distract).Id);break;
            case 796:SendAt(guard,Verb.Accept,Get(Service.Distract).Id);break;
            case 952:SendAt(guard,Verb.Service,slot:1);break;
            case 1020:SendAt(guard,Verb.Inspect,Get(Service.Rest).Id);break;
            case 1021:SendAt(me,Verb.Inspect,Get(Service.Rest).Id);break;
            case 1052:SendAt(guard,Verb.Accept,Get(Service.Rest).Id);break;
            case 1064:SendAt(me,Verb.Accept,Get(Service.Rest).Id);break;
        }
        if(Clock is >=309 and <=397)
        {
            if(Hero.At.X<94)SendAt(me,Verb.None,move:V.UnitX);
            if(guard.Body.At.X<91.56f)SendAt(guard,Verb.None,move:new V(1,-.256f));
        }
        w.Step();reelFrame=Wire.Inspect(w,me);
        if(Clock is 99 or 165 or 454 or 614 or 918 or 1143)Snap("Lager-"+Clock);
        Land!.Visit(Hero.At,Time);Present(false);
        if(Clock==918 && (lurker!.At.Y>0 || !Sim.Sight(Hero,lurker)))
        {GD.PrintErr("DECOY FAILED ",lurker.At,guard.Hint,me.Hint);GetTree().Quit(1);}
        if(Clock>=1210)
        {
            if(me.Tent==0 || me.Shelter==0 || guard.Shelter!=me.Shelter || Hero.NoticeScale>0)
            {GD.PrintErr("SHELTER FAILED ",me.Hint,guard.Hint);GetTree().Quit(1);return;}
            GD.Print($"SHELTER_OK t={Clock} tent={me.Tent} revealed={lurker!.Revealed} rest={me.Shelter}");
            CloseGame();
        }
    }
}
