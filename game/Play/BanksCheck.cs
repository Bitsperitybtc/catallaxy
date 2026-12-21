using System;
using System.Linq;
using Godot;
using Catallaxy.World;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;

internal partial class Playfield
{
    int together=-1,opening=-1,checkedParts,seenOffer,seenPreview;
    bool askedSong,joinedSong,leftSong;
    Order BothBanks(Order before)
    {
        var face=new V(-7.09f,1);
        var order=new Order(default,face,Number:before.Number);
        var view=View!;
        var people=view.People.Players;
        var song=view.People.Offers.FirstOrDefault(x=>x.Kind==Service.Chorus);
        if(Clock>3380)
        {
            GD.PushError($"UFER_TIMEOUT {Hero.Kind} @ {Time} opening={opening} tested={checkedParts} {view.You.Hint}");
            GetTree().Quit(1);return order;
        }
        if(people.Length==4 && together<0)together=Time;
        if(together<0 || Time-together<140)return order;
        if(people.Any(x=>x.Group!=-1 || x.Bot))
        {GD.PushError("Gemeinsame Gruppe oder Bot beim Ufertest");GetTree().Quit(1);return order;}
        if(!askedSong && Hero.Kind==Kind.Sera)
        {
            Aim=face;EnterService(1);askedSong=true;
        }
        if(song!=null && opening<0)
        {
            opening=song.Started;
            GD.Print($"UFER_OPEN {Hero.Kind} offer={song.Id} since={opening} health={Hero.Hp} side={Hero.At.X-Province.River(Hero.At.Y):0.0}");
        }
        if(opening<0)return order;
        int age=Time-opening;
        if(Hero.Kind==Kind.Kael && !joinedSong && song!=null)
        {
            Aim=face;WorldButton(Button.Sit);joinedSong=true;
        }
        if(Hero.Kind is Kind.Liora or Kind.Iven && !joinedSong && song!=null &&
            age>=(Hero.Kind==Kind.Iven?276:97))
        {
            if(seenOffer==0)
            {
                Inspect(song.Id);ActiveRequest=order.Number;seenOffer=Time;
            }
            else if(view.You.Preview==song.Id && Pad.Panel==Layer.Dialog)
            {
                if(seenPreview==0){seenPreview=Time;Snap("Angebot");}
                if(Time-seenPreview>60)
                {
                    int part=Hero.Kind==Kind.Liora?1:2;
                    _UnhandledInput(new InputEventMouseButton{ButtonIndex=MouseButton.Left,Pressed=true,Position=new(652+137*part,406)});
                    if(Outgoing.Verb!=Verb.Accept || Outgoing.Index!=part)
                    {GD.PushError($"Stimme {part} im Dialog verfehlt");GetTree().Quit(1);}
                    else joinedSong=true;
                }
            }
        }
        if(Hero.Kind==Kind.Liora)Config.SilentChoir=age is >=808 and <977;
        if(!leftSong && (Hero.Kind==Kind.Liora && age>1130 || Hero.Kind==Kind.Sera && age>1390))
        {
            Send(new(Verb.Voices,Index:-2));leftSong=true;
        }
        // Check the state that actually reached the audio players, character
        // rigs and lantern meshes on each side, allowing for their fade times.
        int phase=checkedParts;
        if(phase<=4 && age>=(phase switch {0=>705,1=>895,2=>1058,3=>1260,_=>1500}))
        {
            var kael=people.First(x=>Sim.At(x.Id)?.Kind==Kind.Kael);
            int parts=0,poses=0;
            foreach(var p in people)
                if(p.Part>=0 && p.Choir!=0 && p.Beat<=Time)
                {
                    parts|=1<<p.Part;
                    if(Figures.TryGetValue(p.Id,out var actor) && actor.Body?.Clip=="Song")poses|=1<<p.Part;
                }
            int lamps=Land!.PaperMask;
            int sounds=regionMusic?.Polyphony??-1;
            string beats=string.Join("-",people.Where(x=>x.Part>=0).OrderBy(x=>x.Part).Select(x=>x.Beat));
            GD.Print($"UFER {Hero.Kind} age={age} phase={phase} parts={parts} poses={poses} lamps={lamps} sounds={sounds} beats={beats} silent={Config.SilentChoir} kael={kael.Gesture} health={Sim.At(kael.Id)!.Hp}");
            int target=phase switch {3=>5,4=>0,_=>7};
            if(parts!=target || poses!=target || lamps!=target || people.Any(p=>p.Part>=0 && p.Beat%Realm.Bar!=0) ||
               sounds!=(phase==1 && Hero.Kind==Kind.Liora?0:phase switch {3=>2,4=>0,_=>3}) ||
               kael.Gesture!=Gesture.Sit || kael.Choir!=0 || Sim.At(kael.Id)!.Hp!=Sim.At(kael.Id)!.MaxHp)
            {GD.PushError("Ufer nicht im gleichen Takt");GetTree().Quit(1);return order;}
            Snap("Ufer-"+phase);checkedParts++;
        }
        if(checkedParts==5 && age>1590)
        {
            GD.Print($"UFER_OK {Hero.Kind} t={Time} parts=7 visible=7 muted=1 left=5 stopped=0");
            CloseGame();
        }
        return order;
    }
}
