#nullable enable
using System;
using Catallaxy.World;
using Godot;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;
internal partial class Playfield
{
    void VisitCheck()
    {
        void Need(bool condition,string detail)
        {
            if(condition){paperChecks++;return;}
            GD.PushError($"HOST_FAIL {detail} t={Clock} scale={Config.Interface} tap={Pointer} panel={Pad.Panel} at={Hero.At}");
            GetTree().Quit(1);
        }
        bool gifts=Options.Has("--show-find");
        if(gifts && Clock==1)
            foreach(var item in Keepsake.Auen)subject!.Data.Bag.Items[item.Id]=new(1,Observation.Nest(item.Beast));
        int pad=gifts?44:0;
        int turn=(Clock-1)/39;
        if(turn==Bellhouse.All.Length)
        {
            GD.Print($"HOST_OK {paperChecks} scale={Config.Interface} doors={turn}");CloseGame();return;
        }
        var h=Bellhouse.All[turn];
        int step=(Clock-1)%39;
        bool left=h.Room.At.X>.05f;
        void Tap(float x,float y)
        {
            var a=new Vector2(left?30:1410,405);
            PointerAt(a+(new Vector2((left?50:938)+x,y)-a)*Config.Interface);
            Need(ui.Click(Pointer),"miss");
        }
        if(step==0)
        {
            Open(Layer.Game);MoveSight(turn);
            if(h.Id==HomeId.Inn)Hero.Hp=Hero.MaxHp/2;
        }
        if(step==3)
        {
            PointerAt(Screen(h.Tenant,.864f));Need(HoverHost()==h,"body");
            Snap(h.Id+"-Besuch");
        }
        if(step==6){Use();Need(Conversation==h,"keyboard");}
        if(step==10)
        {
            Need(h.Knows(subject!.Data),"acquaintance");
            Snap(h.Id+"-Gespraech");
        }
        if(step==12 && h.Id==HomeId.Inn)Tap(209,538+pad);
        if(step==16)
        {
            if(h.Id==HomeId.Inn)Need(Hero.Hp==Hero.MaxHp,"stew");
            Tap(122,(h.Id==HomeId.Inn?584:534)+pad);
        }
        if(step is 20 or 35)
        {
            Need(Pad.Panel==Layer.Map && ui.InVale && ui.Chosen is V loc && Province.Open(loc),"no route "+h.Id+" "+ui.Chosen);
            Snap(h.Id+"-Weg-"+step);
        }
        if(step==21){Open(Layer.Game);Use();}
        if(step==25)Tap(222,477+pad);
        if(step==28)
        {
            Need(ui.TalkTopic==(gifts?2:1),"second");
            Snap(h.Id+"-Hinweis");
        }
        if(step==30)Tap(122,(h.Id==HomeId.Inn?584:534)+pad);
        show!.Submit(subject!,new(new(default,default,Number:Clock),Outgoing));Outgoing=default;
        show.Step();reelFrame=Wire.Inspect(show,subject!);
        Land!.Visit(Hero.At,Time);Present(false);
    }
}
