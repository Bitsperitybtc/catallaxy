using Godot;
using System;
using System.IO;
using System.Linq;
using Catallaxy.World;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;
internal partial class Playfield
{
    int pairStep,pairAt;
    string wantedPhoto="";
    void Snap(string what)
    {
        if(Options.Value("--trace")=="" || DisplayServer.GetName()=="headless" || wantedPhoto!="")return;
        wantedPhoto=what;
        RenderingServer.FramePostDraw+=TakePicture;
    }
    void TakePicture()
    {
        RenderingServer.FramePostDraw-=TakePicture;
        string folder=Options.Value("--trace");
        Directory.CreateDirectory(folder);
        using var img=GetViewport().GetTexture().GetImage();
        if(img.SavePng(Path.Combine(folder,$"{Hero.Kind}-{wantedPhoto}.png"))!=Error.Ok)
            GetTree().Quit(1);
        wantedPhoto="";
    }

    Order WalkPair(Order cmd)
    {
        var scene=View!;
        bool visitor=Hero.Kind==Kind.Iven;
        var other=scene.People.Players.FirstOrDefault(b=>b.Id!=Hero.Id && !b.Bot);
        var friend=other==null?null:Sim.At(other.Id);
        var sharp=scene.People.Offers.FirstOrDefault(o=>o.Kind==Service.Sharpen);
        var gate=scene.People.Offers.FirstOrDefault(o=>o.Kind==Service.Portal);
        var me=scene.You;
        int elapsed=Time-pairAt;
        void Next(int n,string photo="")
        {
            GD.Print($"PAIR {Hero.Kind} @ {Time}   {pairStep} -> {n}   pos {Hero.At}  split {Hero.Split}  note {me.Hint}");
            if(photo!="")Snap(photo);
            pairAt=Time;pairStep=n;
        }
        void Confirm(long id){Send(new(Verb.Accept,id));Inspecting=0;}
        if(Clock>2700 || Time>3900 && pairStep==0 && Clock>540)
        {
            GD.PushError($"PAIR_TIMEOUT {Hero.Kind} {pairStep} {Hero.At} {me.Hint}");
            GetTree().Quit(2);return cmd;
        }
        if(pairStep==0 && friend!=null && Clock>40)
        {
            Next(visitor?2:1,"platz");return cmd;
        }
        if(pairStep<19 && friend==null)return cmd;
        switch(pairStep)
        {
            case 1 when elapsed>=36:EnterService(0);Next(9);break;
            case 2 when sharp!=null:Inspect(sharp.Id);Next(3);break;
            case 3 when sharp!=null && me.Preview==sharp.Id && elapsed>24:Next(4,"schliff");break;
            case 4 when elapsed>20:Send(new(Verb.Decline));Inspecting=0;Next(5);break;
            case 5 when me.Preview==0 && elapsed>14 && sharp!=null:Inspect(sharp.Id);Next(6);break;
            case 6 when me.Preview>0 && elapsed>18:Confirm(me.Preview);Next(7);break;
            case 7 when Hero.Split && elapsed>32:Next(8,"annahme");break;
            case 8 when elapsed>29:Send(new(Verb.DropEffect));Next(9);break;
            case 9:
                if(visitor?!Hero.Split:friend!.At.X>0)Next(10);
                break;
            case 10:
                var dest=new V(visitor?18.5f:16.55f,visitor?1.18f:1.75f);
                if(V.Distance(Hero.At,dest)>.32f)return cmd with {Move=dest-Hero.At,Aim=dest};
                Next(11,"weg");break;
            case 11:
                if(visitor && elapsed>30 && friend!.At.X>15 && V.Distance(Hero.At,friend.At)<3)
                {Send(new(Verb.Service,(int)Stone.Town,0));Next(12);}
                else if(!visitor && gate!=null)Next(13,"portal");
                break;
            case 12 when gate!=null && friend!.At.X<2:
                Inspect(gate.Id);Next(17);break;
            case 13 when gate!=null && elapsed>34:Inspect(gate.Id);Next(14);break;
            case 14 when gate!=null && me.Preview==gate.Id && elapsed>26:Next(15,"vorschau");break;
            case 15 when elapsed>22:Send(new(Verb.Decline));Inspecting=0;Next(16);break;
            case 16 when me.Preview==0 && elapsed>40 && gate!=null && Hero.At.X>12:Inspect(gate.Id);Next(17);break;
            case 17 when me.Preview>0 && elapsed>32:Confirm(me.Preview);Next(18);break;
            case 18 when Hero.At.X<2 && friend!.At.X<2:
                if(elapsed>34)Next(19,"ankunft");break;
            case 19 when elapsed>68:
                if(Hero.Split || Hero.At.Length()>2 || gate==null || gate.Places!=3)
                    {GD.PushError("PAIR_CHECK failed");GetTree().Quit(2);break;}
                GD.Print($"PAIR_OK {Hero.Kind} {Time} · Plätze {gate.Places} · Verbindung aktiv {!network!.Closed}");
                pairStep++;CloseGame();break;
        }
        return cmd;
    }
}
