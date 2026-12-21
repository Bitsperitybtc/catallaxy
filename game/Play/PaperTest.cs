using System;
using System.Linq;
using Catallaxy.World;
using Godot;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;

internal partial class Playfield
{
    int paperChecks;
    // A filled field book in a disposable archive exercises every button.
    // The corresponding observations, physical kills and timing are checked
    // with an initially empty book in the Lowland simulation tests.
    void FieldPaper()
    {
        void Need(bool condition,string detail)
        {
            if(condition){paperChecks++;return;}
            GD.PushError($"PAPER_FAIL {detail} t={Clock} scale={Config.Interface} tap={Pointer} layer={Pad.Panel}");
            GetTree().Quit(1);
        }
        void Tap(float x,float y)
        {
            PointerAt(ui.MapPixel(new(x,y)));
            Need(ui.Click(Pointer),"miss");
            PointerAt(new(1412,801));
        }
        var data=subject!.Data;
        Kind[] all=Species.All.Keys.OrderBy(k=>ValeHunts.Local(k) || k is Kind.Moss or Kind.Otter or Kind.Root or Kind.Willow or Kind.Iria?0:1).ToArray();
        const int count=9;
        if(Clock==1)
        {
            foreach(var k in all)data.Bestiary[k]=new(){Seen=1,Kills=1,Counters=2,Weathers=7};
            Open(Layer.Guide);
        }
        if(Clock>=9)
        {
            int index=(Clock-9)/20,step=(Clock-9)%20;
            if(index==all.Length)
            {
                GD.Print($"PAPER_OK {paperChecks} species={index} pinTests={count} scale={Config.Interface}");CloseGame();return;
            }
            var k=all[index];
            var site=k==Kind.Iria?Bellvale.Mouth:Observation.Nest(k);
            if(step==0 && index==count)Tap(373,191);
            if(step==2)Tap(331,241+49*(index<count?index:index-count));
            if(step==6)
            {
                Need(ui.SelectedSpecies==k,"wrong species "+k);
                if(index<count || index==all.Length-1)Snap("Buch-"+k);
            }
            if(index<count)
            {
                if(step==8)Tap(1154,377);
                if(step==11)
                {
                    Need(ui.InVale && Pad.Panel==Layer.Map && ui.Chosen==site,"map "+k);
                    Tap(1114,647);
                }
                if(step==14)
                {
                    Need(data.Pins.Contains(site),"pin "+k);
                    if(k==Kind.Crab || k==Kind.Heron)Snap("Fundort-"+k);
                }
                if(step==16)Tap(1112,647);
                if(step==18){Need(data.Pins.Count==0,"clear "+k);Open(Layer.Guide);}
            }
        }
        show!.Submit(subject,new(new(default,default,Number:Clock),Outgoing));Outgoing=default;
        show.Step();reelFrame=Wire.Inspect(show,subject);
        Land!.Visit(Hero.At,Time);Present(false);
    }

    void PaperTest()
    {
        void Need(bool condition,string detail)
        {
            if(condition){paperChecks++;return;}
            GD.PushError($"PAPER_FAIL {detail} t={Clock} scale={Config.Interface} tap={Pointer} panel={Pad.Panel}");
            GetTree().Quit(1);
        }
        void Tap(float x,float y)
        {
            PointerAt(ui.MapPixel(new(x,y)));
            Need(ui.Click(Pointer),"miss");
        }
        if(Clock==1)Open(Layer.Map);
        if(Clock==9)
        {
            Need(ui.InVale,"local page");
            foreach(var p in Bellvale.Places.Select(q=>q.At).Concat(Bellhouse.All.Select(h=>h.Apron)))
            {
                var place=Chart.Vale.Plot(p);
                PointerAt(ui.MapPixel(new(place.X,place.Y)));
                Need(ui.MapTarget(out var spot) && V.Distance(p,spot)<.001f,p.ToString());
            }
            PointerAt(new(1400,790));Snap("Auen");
        }
        if(Clock==14)Tap(1110,163);
        if(Clock is >=20 and <68 && Clock%6==2)
        {
            int n=(Clock-20)/6;
            Tap(1130,217+36*n);
            Need(ui.Chosen==Bellhouse.All[n].Apron,"door "+n);
            var expected=Bellhouse.All[n].Apron;
            var door=Chart.City.Plot(expected);
            PointerAt(ui.MapPixel(new(door.X,door.Y)));
            Need(ui.MapTarget(out var spot) && V.Distance(spot,expected)<.001f,"inset "+n);
            PointerAt(new(1400,790));
            if(n is 0 or 6)Snap("Haus-"+n);
        }
        if(Clock==68)Tap(1243,169);
        if(Clock==71)Tap(1200,508);
        if(Clock==76){Tap(1044,219);Snap("Ferne");}
        if(Clock==83)
        {
            var p=Chart.Vale.Plot(Bellvale.Mouth);
            Tap(p.X,p.Y);
            Need(ui.Chosen==Bellvale.Mouth,"field choice");
        }
        if(Clock==88)Tap(1111,648);
        if(Clock==94)
        {
            Need(subject!.Data.Pins is [var pin] && pin==Bellvale.Mouth,"saved spot");
            Snap("Markiert");
        }
        if(Clock==98)Tap(1111,648);
        if(Clock==105)
        {
            Need(subject!.Data.Pins.Count==0,"removed");
            Tap(706,112);Need(!ui.InVale,"overview");
        }
        if(Clock==112)Snap("Provinz");
        if(Clock==120)Tap(466,169);
        if(Clock==127)
        {
            Need(ui.InVale,"return");
            Tap(1210,111);Need(Pad.Panel==Layer.Game,"close");
        }
        if(Clock==130)Open(Layer.Map);
        if(Clock==135)Tap(870,107);
        if(Clock==141)
        {
            Snap("Geruechte");
            foreach(var note in Bellwalk.Leaves)subject!.Data.Memories.Add(note.Memory);
        }
        if(Clock==147)Snap("Entdeckungen");
        if(Clock is >=150 and <214)
        {
            int k=(Clock-150)/8,step=(Clock-150)%8;
            var note=Bellwalk.Leaves[k];
            if(step==0)Tap(799,225+k*44);
            if(step==3)
            {
                Need(ui.InVale && ui.Chosen==note.Site.At,"note "+note.PlaceId);
                if(k is 3 or 7)Snap("Ort-"+note.PlaceId);
            }
            if(step==4)Tap(866,108);
        }
        if(Clock==216)Tap(510,606);
        if(Clock==221)Snap("Wasserzeichen");
        if(Clock==225)Tap(300,535);
        if(Clock==229)
        {
            Need(ui.InVale && ui.Chosen==Bellvale.Mouth,"find lake");
            subject!.Data.Memories.Add(Lake.Victory);subject.Data.Memories.Add(Lake.Homecoming);
            subject.Data.Memories.Add(Lake.Fold);
            Tap(880,104);
        }
        if(Clock==233)Tap(514,602);
        if(Clock==237)Snap("Seegeschichten");
        if(Clock==240)Tap(310,535);
        if(Clock==243)
        {
            Need(ui.InVale && ui.Chosen==Bellhouse.All[(int)HomeId.Mill].Apron,"find mill");
            Tap(886,104);
        }
        if(Clock==247)Tap(704,606);
        if(Clock==251)Snap("Andere");
        if(Clock==254)Tap(625,166);
        if(Clock==258)Tap(328,486);
        if(Clock==262)
        {
            Need(ui.InVale && ui.Chosen==Bellvale.Forest.A,"back to regional exit");
            Snap("Waldrand");
        }
        if(Clock==266)Tap(1200,648);
        if(Clock==270){Need(!ui.InVale,"cross boundary");Snap("Handelsweg");}
        if(Clock==274)Tap(324,486);
        if(Clock==278)Need(ui.InVale && ui.Chosen==Bellvale.Forest.A,"exit retained");
        show!.Submit(subject!,new(new(default,default,Number:Clock),Outgoing));Outgoing=default;
        show.Step();reelFrame=Wire.Inspect(show,subject!);
        Land!.Visit(Hero.At,Time);Present(false);
        if(Clock==282)
        {
            GD.Print($"PAPER_OK {paperChecks} scale={Config.Interface} home={Hero.At}");
            CloseGame();
        }
    }
}
