using System;
using Catallaxy.World;
using Godot;

namespace Catallaxy.Play;
internal partial class Playfield
{
    internal static bool ValidKey(string code)
    {
        if(!Keymap.Assignable(code))return false;
        if(code.StartsWith("Mouse",StringComparison.Ordinal))return true;
        return Enum.TryParse<Key>(code,out var value) && Enum.IsDefined(value) && value.ToString()==code;
    }
    internal static string Keycap(Binding chord)
    {
        // Keep physical positions stable between layouts and show the key
        // actually printed on the keyboard. Numbers are treated as positions.
        if(chord.Code.Length==1 && chord.Code[0] is >= 'A' and <= 'Z' &&
            DisplayServer.GetName()!="headless")
        {
            var label=DisplayServer.KeyboardGetLabelFromPhysical((Key)chord.Code[0]);
            if((long)label is >32 and <65536 && !char.IsControl((char)label))
                return (chord with {Code=char.ToUpperInvariant((char)label).ToString()}).ToString();
        }
        return chord.ToString();
    }

    static bool Pressed(string code)
    {
        if(code.StartsWith("Mouse",StringComparison.Ordinal))
            return Enum.TryParse<MouseButton>(code.AsSpan(5),out var button) && Input.IsMouseButtonPressed(button);
        return Enum.TryParse<Key>(code,out var key) && Input.IsPhysicalKeyPressed(key);
    }
    void RegisterKey(string code,bool shift)
    {
        if(code=="Shift")return;
        if(!ValidKey(code)){Note("Diese Taste ist reserviert.");return;}
        var chord=new Binding(code,shift);
        var key=Listening;
        if(!Pad.Keys.TrySet(key,chord,out var other))
        {
            Note(other!=Button.None?$"{Keycap(chord)} ist belegt   ·   {Overlay.ActionName(other)}":"Diese Taste ist reserviert.");
            return;
        }
        StoreKey(key);
    }
    internal void EraseServiceKey(Button b)
    {
        if(!Pad.Keys.Unbind(b))return;
        StoreKey(b);
    }
    void StoreKey(Button b)
    {
        bool saved=Config.Set(Pad.Keys);recorder?.ObserveKeys(Pad.Keys);
        Listening=Button.None;
        Note(saved?$"{Overlay.ActionName(b)}   ·   {Pad.Keys.Label(b)}":Config.Warning);
        if(Options.Has("--key-check"))GD.Print($"KEY_STORE {Pad.Keys.Profile} {Pad.Keys.Variant} {b} {Pad.Keys.Label(b)}");
    }
    internal void ResetKeys()
    {
        var clean=new Keymap(Pad.Keys.Profile,Pad.Keys.Variant);
        // Keep the command sequence and held-key guard of this connection.
        if(!Pad.Keys.Restore(clean.Keys))return;
        bool saved=Config.Set(Pad.Keys);recorder?.ObserveKeys(Pad.Keys);
        Note(saved?"Standardbelegung wiederhergestellt":Config.Warning);
    }
}
