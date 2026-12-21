using Godot;
using System;
using Catallaxy.World;
namespace Catallaxy.Play;
internal partial class Playfield
{
    FieldTrip? trip;
    int photo,dialogs;
    Order FourFriends(Order cmd)
    {
        trip??=new(4){Log=s=>GD.Print(s)};
        var view=View!;
        if(!ended && Clock>8700)
        {
            GD.PushError($"GROUP_TIMEOUT {Hero.Kind} @ {trip.Stage} pos {Hero.At} {view.You.Hint}");
            GetTree().Quit(1);return cmd;
        }
        var result=trip.Decide(view);
        var r=result.Request;
        if(stage!=trip.Stage)
        {
            stage=trip.Stage;entered=Time;
            if(stage==3){Open(Layer.Guild);Snap("gilde");}
            if(stage==4){Open(Layer.Social);Snap("gruppe");}
            if(stage==5){Talk();Draft="Ich bin dabei!";Snap("chat");}
            if(stage==6){Open(Layer.Game);Snap("signal");}
            if(stage is 9 or 12 or 16 or 21 or 22 or 25)Snap($"gemeinsam-{stage}");
            if(stage==26 && !ended)
            {
                GD.Print($"GROUP_OK {Hero.Kind} t={Time} xp={view.You.Data.Experience} guild={view.You.Data.Guild} letters={view.You.Posts.Count} entries={trip.Bestiary} home={view.You.Data.Home} deaths={trip.Deaths}");
                ended=true;
            }
        }
        if(stage==21 && Time-entered>77 && photo==0){photo++;Snap("weidenkrone");}
        if(stage==24 && view.You.Preview>0 && dialogs==0){dialogs++;Snap("rueckfahrt");}
        if(ended && Time-entered>85)CloseGame();
        if(r.Verb==Verb.Inspect)
        {
            Inspecting=r.Id;ActiveRequest=cmd.Number;PreviewUntil=Time+500;
        }
        if(r.Verb is Verb.CreateGuild or Verb.Chat)
        {
            // Exercise the real key path, including a combat letter and Enter.
            Talk(r.Verb==Verb.CreateGuild);
            To=(Audience)r.Index;
            foreach(char symbol in r.Text)
            {
                using var letter=new InputEventKey{Keycode=Key.Q,PhysicalKeycode=Key.Q,Unicode=symbol,Pressed=true};
                _UnhandledInput(letter);
            }
            using var confirm=new InputEventKey{Keycode=Key.Enter,Pressed=true};
            _UnhandledInput(confirm);
            if(Outgoing!=r || Pad.Aiming!=Slot.None || Hero.Action.Slot!=Slot.None)
            {GD.PushError($"CHAT_ORDER {Outgoing} vs {r}");GetTree().Quit(1);}
        }
        else
        {
            if(r.Verb is Verb.Accept or Verb.Decline){Inspecting=0;Open(Layer.Game);}
            Outgoing=r;
        }
        return result.Command with {Number=cmd.Number};
    }
}
