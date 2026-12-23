#nullable enable
using System;
using System.Collections.Generic;
using V = System.Numerics.Vector2;

namespace Catallaxy.World;

public enum Profile : byte { Mouse, Wasd }
public enum Layout : byte { Direct, Shift, Reference }
public enum Button : byte
{
    None, Q, W, E, R, D, F, A, S, Dodge, Basic,
    Move, Stop, Up, Down, Left, Right, Travel, Service1, Service2, Service3,
    Use, Book, Profile, Ping, Map, Social, Beckon, Sit, Point, Pose, Guide, Match, AttackMove, Pouch
}

public readonly record struct Binding(string Code,bool Shift=false)
{
    public override string ToString() => (Shift ? "⇧ " : "")+ (Code switch {
        "MouseLeft"=>"LMB","MouseRight"=>"RMB","MouseMiddle"=>"Mitte",
        "MouseXbutton1"=>"M4","MouseXbutton2"=>"M5","Space"=>"Leertaste","Key1"=>"1","Key2"=>"2","Enter"=>"Enter",
        "KpEnter"=>"Num Enter","Backspace"=>"Rücktaste","Delete"=>"Entf","Insert"=>"Einfg",
        "Up"=>"↑","Down"=>"↓","Left"=>"←","Right"=>"→","Pageup"=>"Bild ↑","Pagedown"=>"Bild ↓",
        {Length:4} when Code.StartsWith("Key",StringComparison.Ordinal) && char.IsDigit(Code[3])=>Code[3..],
        _=>Code
    });
}

// One instance per profile and test variant. Key names are physical; the view translates
// display labels, including extra mouse buttons. No lookup is repeated on release.
public sealed class Keymap
{
    public readonly Dictionary<Button,Binding> Keys=[];
    public Func<Binding,string>? Localize;
    public readonly Layout Variant;
    public readonly Profile Profile;
    public Keymap(Profile profile=Profile.Mouse,Layout variant=Layout.Direct)
    {
        Profile=profile;Variant=variant;
        bool keyboard=profile==Profile.Wasd;
        Keys[Button.Q]=new("Q"); Keys[Button.W]=new(keyboard?"F":"W");
        Keys[Button.E]=new("E"); Keys[Button.R]=new("R");
        if(variant==Layout.Direct)
        {
            Keys[Button.D]=new(keyboard?"Key1":"D"); Keys[Button.F]=new(keyboard?"Key2":"F");
            Keys[Button.A]=new(keyboard?"Key3":"A"); Keys[Button.S]=new(keyboard?"Key4":"S");
        }
        else if(variant==Layout.Shift)
        {
            Keys[Button.D]=new("Q",true); Keys[Button.F]=new("E",true);
            Keys[Button.A]=new("R",true); Keys[Button.S]=new(keyboard?"F":"W",true);
        }
        Keys[Button.Dodge]=new("Space"); Keys[Button.Basic]=new("MouseLeft");
        Keys[Button.Move]=new("MouseRight"); Keys[Button.Stop]=new("X");
        if(keyboard)
        {
            Keys[Button.Up]=new("W");Keys[Button.Left]=new("A");
            Keys[Button.Down]=new("S");Keys[Button.Right]=new("D");
        }
        Keys[Button.Travel]=new("C"); Keys[Button.Use]=new("V"); Keys[Button.Profile]=new("Tab");
        Keys[Button.Book]=new("B"); Keys[Button.Ping]=new("G"); Keys[Button.Map]=new("M");
        Keys[Button.Social]=new("H"); Keys[Button.Pouch]=new("I");
        Keys[Button.AttackMove]=new("MouseRight",true);
        Keys[Button.Beckon]=new("J"); Keys[Button.Sit]=new("K");
        Keys[Button.Point]=new("L"); Keys[Button.Pose]=new("P");Keys[Button.Guide]=new("N");Keys[Button.Match]=new("T");
    }
    public Button Find(Binding chord)
    {
        foreach(var (button,key) in Keys)if(chord==key)return button;
        if(chord.Shift)foreach(var (button,key) in Keys)
            if(!key.Shift && chord.Code==key.Code)return button;
        return Button.None;
    }
    public bool TrainingKey(string code,bool shift,bool ctrl)=>
        code is "F1" or "F2" or "F3" or "F4" or "F5" or "F6" or "F7" or "F8" or "F9" &&
        (ctrl || Find(new(code,shift))==Button.None);
    public string Shortcut(string code)=>TrainingKey(code,false,false)?code:"Strg+"+code;
    public static bool Assignable(string? code)
    {
        if(string.IsNullOrEmpty(code) || code.Length>42 ||
            code is "None" or "Escape" or "Shift" or "Enter" or "KpEnter" or "Unknown")return false;
        if(code.StartsWith("Mouse",StringComparison.Ordinal))
            return code is "MouseLeft" or "MouseRight" or "MouseMiddle" or "MouseXbutton1" or "MouseXbutton2";
        if(!char.IsAsciiLetter(code[0]))return false;
        foreach(char c in code)if(!char.IsAsciiLetterOrDigit(c))return false;
        return true;
    }
    static bool Optional(Button b)=>b is >=Button.Service1 and <=Button.Service3;
    public bool Unbind(Button button)=>Optional(button) && Keys.Remove(button);

    // Check the final map as a whole. A saved swap of two keys cannot be
    // validated one key at a time against the old defaults.
    public bool Restore(IReadOnlyDictionary<Button,Binding>? bindings,Func<string,bool>? available=null)
    {
        if(bindings==null || bindings.Count>=Enum.GetValues<Button>().Length)return false;
        var normal=new Keymap(Profile,Variant);
        foreach(var (button,key) in bindings)
        {
            if(!normal.Keys.ContainsKey(button) && !Optional(button) || !Assignable(key.Code) ||
                available!=null && !available(key.Code))return false;
            normal.Keys[button]=key;
        }
        var unique=new HashSet<Binding>();
        foreach(var bind in normal.Keys.Values)
            if(!unique.Add(bind))return false;
        Keys.Clear();
        foreach(var pair in normal.Keys)Keys.Add(pair.Key,pair.Value);
        return true;
    }
    public bool TrySet(Button button,Binding chord,out Button conflict)
    {
        conflict=Button.None;
        if(button==Button.None || (!Keys.ContainsKey(button) && !Optional(button)) || !Assignable(chord.Code))return false;
        foreach(var (other,key) in Keys)
            if(other!=button && key==chord){conflict=other;return false;}
        Keys[button]=chord;
        return true;
    }
    public string Label(Button button)=>Keys.TryGetValue(button,out var bind)?Localize?.Invoke(bind)??bind.ToString():"–";
}

public enum InputEdge:byte { None, Move, Stop, Attack }
public readonly record struct Order(V Move,V Aim,Slot Cast=Slot.None,bool Attack=false,int Number=0,int Selected=-1,
    int Charge=0,Slot Held=Slot.None,InputEdge Edge=InputEdge.None,bool Turned=false)
{
    public bool Drawing=>Held!=Slot.None;
    public bool HasAction=>Cast!=Slot.None || Attack || Drawing || Move!=default || Edge!=InputEdge.None;
    public bool Ordered=>Cast!=Slot.None || Edge!=InputEdge.None;
    public bool Finite=>float.IsFinite(Move.X) && float.IsFinite(Move.Y) && float.IsFinite(Aim.X) && float.IsFinite(Aim.Y)
        && MathF.Abs(Aim.X)<10000 && MathF.Abs(Aim.Y)<10000 && Move.LengthSquared()<1e9f &&
        (int)Cast<=(int)Slot.Basic && (int)Held<=(int)Slot.Basic && Edge<=InputEdge.Attack && Charge is >=0 and <=120;
}
public readonly record struct Press(Button Button,V At,bool Started,bool Aborted=false);
public enum Layer : byte { Game, Wheel, Placement, Book, Chat, Dialog, Menu, Map, Social, Bind, Guide, War, Results, Guild }
public sealed class Controls
{
    readonly Dictionary<string,Button> held=[];
    readonly HashSet<string> blocked=[];
    public Keymap Keys {get; private set;}
    public Layer Panel;
    public bool Preview;
    public Slot Aiming {get; private set;}
    bool drawing,carried;
    public int Since {get; private set;}
    public int Sequence {get; private set;}
    InputEdge edge;
    bool attacking;
    public bool RangeHeld=>Panel==Layer.Game && held.ContainsValue(Button.AttackMove);
    public bool MoveHeld=>Panel==Layer.Game && held.ContainsValue(Button.Move);
    public bool AttackHeld=>!TextEntry && held.ContainsValue(Button.Basic);
    public bool TextEntry=>Panel is Layer.Chat or Layer.Bind or Layer.Menu;
    public bool CanChange=>held.Count==0 && Aiming==Slot.None && !pending.HasAction && Panel==Layer.Game;
    Order pending;
    Order? secondEdge;
    int priority;
    public Controls(Keymap keys) { Keys=keys; }

    public V Direction=>new(
        (held.ContainsValue(Button.Right)?1:0)-(held.ContainsValue(Button.Left)?1:0),
        (held.ContainsValue(Button.Down)?1:0)-(held.ContainsValue(Button.Up)?1:0));

    public void Cancel()
    {
        Panel=Layer.Game;
        Aiming=Slot.None;
        pending=default;secondEdge=null;priority=0;edge=InputEdge.None;attacking=drawing=carried=false;
    }
    public void Clear()
    {
        Cancel();
        foreach(string code in held.Keys)blocked.Add(code);
        held.Clear();
    }
    public void ReleaseMissing(Func<string,bool> pressed)=>blocked.RemoveWhere(code=>!pressed(code));
    public void Rejoin()
    {
        Clear();
        Sequence=0;
    }
    public bool Switch(Keymap keys,bool hostile)
    {
        if(hostile || !CanChange)return false;
        Clear();Keys=keys;return true;
    }
    public void Open(Layer layer)
    {
        Clear();Panel=layer;
    }
    public Press Down(Binding key,V cursor,int tick,Hero hero,Loadout build,int selected=-1,Skill? current=null)
    {
        if(TextEntry || held.ContainsKey(key.Code) || blocked.Contains(key.Code))return default;
        var button=Keys.Find(key);
        if(button==Button.None)return default;
        held.Add(key.Code,button);
        // A bow is lowered by a click on the ground. A gathering spell walks
        // along and is dropped with the stop key.
        if(button==Button.Move && (Aiming!=Slot.None && !carried || Panel is Layer.Wheel or Layer.Placement))
        {
            Cancel();return new(button,cursor,false,true);
        }
        if(Panel==Layer.Game)
        {
            if(button==Button.Stop)
            {
                Clear();edge=InputEdge.Stop;
                return new(button,cursor,true);
            }
            if(button is Button.Move or Button.Up or Button.Down or Button.Left or Button.Right or Button.AttackMove)
            {
                edge=InputEdge.Move;
                // Two pointer events may arrive before the same simulation
                // step. A later move overrides an unstarted manual swing.
                if(pending.Attack)pending=default;
            }
            if(button==Button.Basic && Aiming==Slot.None)edge=InputEdge.Attack;
        }
        if(button>Button.Basic)return new(button,cursor,true);
        var slot=(Slot)button;
        var skill=current??hero.SkillAt(slot,build);
        if(slot is Slot.A or Slot.S && !build.Sheet)return default;
        // Some things go together with a held key: the dodge, and Nyra's thread.
        if((slot==Slot.Dodge || skill.Rides) && carried && Aiming!=Slot.None)
        {
            Queue(slot,cursor,selected,0,true);
            return new(button,cursor,true);
        }
        if(slot==Slot.Basic && (Aiming!=Slot.None || Panel!=Layer.Game))
        {
            held.Remove(key.Code);
            return default;
        }
        if(Panel!=Layer.Game)Panel=Layer.Game;
        // Keep ownership of the physical bow key throughout a vault.
        // E is immediate even with previews. Only this pair overlaps.
        if(slot==Slot.E && drawing && skill.Reactive && skill.Shape==Shape.Dash &&
            (Aiming==Slot.Q || pending.Cast==Slot.Q))
        {
            if(pending.Cast==Slot.Q)secondEdge=new(default,cursor,Slot.E,Selected:selected);
            else Queue(slot,cursor,selected,0,true);
            return new(button,cursor,true);
        }
        if(slot!=Slot.Basic && !skill.Reactive &&
           (skill.Shape==Shape.Charge && build.C!=4 || skill.Holds || Preview && skill.Shape!=Shape.Self))
        {
            if(priority>1)return default;
            carried=skill.Holds;drawing=carried || skill.Shape==Shape.Charge && build.C!=4; Aiming=slot; Since=tick;return new(button,cursor,false);
        }
        Aiming=Slot.None;
        Queue(slot,cursor,selected,0,skill.Reactive);
        return new(button,cursor,true);
    }
    public Press Up(string code,V cursor,int tick,int selected=-1)
    {
        blocked.Remove(code);
        if(!held.Remove(code,out var button) || Aiming==Slot.None || (int)button!=(int)Aiming || TextEntry)
            return default;
        // Two edges in one frame still get two ordered simulation steps.
        if(Aiming==Slot.Q && drawing && pending.Cast==Slot.E)
            secondEdge=new(default,cursor,Slot.Q,Selected:selected);
        else Queue(Aiming,cursor,selected,Math.Clamp(tick-Since,0,120),false);
        Aiming=Slot.None;
        return new(button,cursor,true);
    }
    void Queue(Slot slot,V at,int selected,int charge,bool reactive)
    {
        int p=slot==Slot.Dodge?3:reactive?2:slot==Slot.Basic?0:1;
        if(priority>p)return;
        priority=p;
        pending=new(default,at,slot==Slot.Basic?Slot.None:slot,slot==Slot.Basic,0,selected,charge);
    }
    public Order Next(V move,V cursor,bool attack=false,int selected=-1)
    {
        var cmd=pending;
        bool after=secondEdge?.Cast==Slot.Q && cmd.Cast==Slot.E;
        pending=after || secondEdge?.Cast==Slot.E && cmd.Cast==Slot.Q?secondEdge!.Value:default;
        secondEdge=null;priority=pending.Cast==Slot.E?2:after?1:0;
        int n=++Sequence;
        var input=edge;edge=InputEdge.None;
        if(Panel!=Layer.Game)return new(default,cursor,Number:n);
        if(!cmd.HasAction)cmd=new(default,cursor,Selected:selected,Attack:Aiming==Slot.None && (AttackHeld || attack));
        if(input==InputEdge.Stop && cmd.Cast==Slot.None)return new(default,cursor,Number:n,Edge:input);
        if(input==InputEdge.Move && !attack && cmd.Attack)cmd=cmd with {Attack=false};
        if(cmd.Attack && !attacking)input=InputEdge.Attack;
        attacking=cmd.Attack;
        var draw=!drawing?Slot.None:after?Slot.Q:carried || Aiming==Slot.Q?Aiming:Slot.None;
        if(draw!=Slot.None && !carried && cmd.Cast==Slot.E && Direction==default)move=default;
        return cmd with {Move=move,Number=n,Held=draw,Edge=input};
    }
}
