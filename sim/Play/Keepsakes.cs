#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using V=System.Numerics.Vector2;

namespace Catallaxy.World;

// These values are part of the save. The ordering in the bag and the picture
// on the atlas are independent of both these ids and the creature numbers.
public enum Trinket:byte { None,Wax,Tusk,Eye,Feather,Pebble,Cap,Root,Sprout,Bell }

public sealed record Keepsake(Trinket Id,int Tile,Kind Beast,string Name,string Effect,
    string Pearl,string Spirit,HomeId House,string Remark,string Hue)
{
    public static readonly Keepsake[] Auen=[
        new(Trinket.Wax,0,Kind.Bumble,"Sonnenwachs",
            "Goldene Bienen weisen dir auf dem Festland den Weg zurück zum Markt in Brückenhain.",
            "Honigperle","Pippa",HomeId.Mill,
            "Brich ein Krümelchen ab. Riecht nach meinem Apfelbrot, oder? Die kleinen Bienen finden den Markt sogar im Nebel. Hinter dem Apfeltor kannst du es ausprobieren.","ffbe59"),
        new(Trinket.Tusk,1,Kind.Boar,"Apfelzahn",
            "Auf den Wegen der Auen und auf der östlichen Landstraße läufst du 14 % schneller.",
            "Mostperle","Knut",HomeId.Guild,
            "An der Spitze klebt feiner Straßenstaub. Ich hab einen Eber bis zur Kelter verfolgt. Auf dem Feld konnte ich ihn einholen. Auf dem Weg war er jedes Mal schneller.","ff9866"),
        new(Trinket.Eye,2,Kind.Crab,"Glasauge",
            "Entdecke im Umkreis von 38 Metern verborgene Orte und die Türen fremder Häuser.",
            "Scherbenperle","Klick",HomeId.Kiln,
            "Halte es gegen das Licht. Wenn du drüben am Mühlrad einen Glanz siehst, geh mal hin. In dem Glas spiegeln sich die Dinge, an denen du bisher vorbeigelaufen bist.","8cc6ff"),
        new(Trinket.Feather,3,Kind.Heron,"Leuchtfeder",
            "Die Feder wirft Licht auf den Boden und hebt die Ränder der Ufer im Dunkeln hervor.",
            "Laternenperle","Lumi",HomeId.Herbalist,
            "Siehst du die grüne Stelle am Kiel? Da sitzt das Licht. Am klarsten leuchtet es in der Nacht am südlichen Ufer. Schau dir damit mal die Blüteninsel an.","72ffdc"),
        new(Trinket.Pebble,4,Kind.Otter,"Glatter Kiesel",
            "An den Ufern, auf Brücken und Stegen der Auen bist du 22 % schneller. In der Furt bremst dich das Wasser nicht mehr.",
            "Bachperle","Plitsch",HomeId.Boats,
            "Lass ihn über den Bach hüpfen. Wenn er das andere Ufer erreicht, bist du schon drüben. Auf den alten Bohlen vor dem halben Rad geht es besonders gut.","73e9ff"),
        new(Trinket.Cap,5,Kind.Moss,"Tauhut",
            "Deine natürliche Heilung nach dem Kampf steigt um die Hälfte. Beim gemeinsamen Singen gilt die stärkere Heilung des Chors.",
            "Tauperle","Tupf",HomeId.Inn,
            "Der Tropfen bleibt auch bei Hitze unter dem Hut. Wenn du ihn in die Hand nimmst, schließen sich die Schrammen schneller. Passt gut zu meiner Suppe.","fec6cf"),
        new(Trinket.Root,6,Kind.Root,"Ringwurzel",
            "Deine Schritte werden leise. Wilde Tiere bemerken dich erst aus 25 % geringerer Entfernung.",
            "Moosperle","Murmel",HomeId.Lodge,
            "Ich flechte mir so einen Ring um jeden Stiefel. Früher haben mich die Otter schon auf der Brücke gehört. Jetzt komme ich nah genug, um die weißen Schnurrhaare zu zählen.","c3e87c"),
        new(Trinket.Sprout,7,Kind.Willow,"Königstrieb",
            "Zeigt die Spur des nächsten Auentiers, dessen Perle dir fehlt, bis zu 60 Meter weit.",
            "Kronenperle","Wipfel",HomeId.Gauges,
            "Leg den Trieb aufs Wasser. Er dreht sich zu den Tieren, deren Perle dir noch fehlt. Der Weidenkönig hat auf die gleiche Weise über sie gewacht.","f2d580")
    ];
    public static readonly Keepsake Echo=new(Trinket.Bell,8,Kind.Iria,"Zweite Glocke",
        "Trage sie vor der Mühle. Ihr Klang öffnet den kurzen Abstieg zum hängenden See.",
        "Klangperle","Tilli",HomeId.Mill,
        "Hörst du den dritten Ton? Früher wurde am Ende der Schicht unten im See geläutet. Jetzt kann ich wieder antworten. Probier es am Steg vor der Mühle aus.","f2ab78");
    public static Keepsake? Get(Trinket id)=>id==Trinket.Bell?Echo:Array.Find(Auen,x=>x.Id==id);
    public static Keepsake? From(Kind k)=>k==Kind.Iria?Echo:Array.Find(Auen,x=>x.Beast==k);
    public static bool Road(V p)=>p.Y is >-120 and <120 &&
        (p.X<Bellvale.Join?Bellvale.Map.RoadDistance(p)<.44f:Province.Pathway(p));
    public static bool Waterside(V p)=>p.Y is >-120 and <120 && p.X<Bellvale.Join &&
        (Bellvale.StreamEdge(p)<2.78f || Bellvale.Marsh(p)<2.78f || Bellvale.OnPier(p) ||
         Bellvale.OnBridge(p) || p.Y>=51 && p.X is >=-95 and <124 && Bellvale.Outline.Edge(p)<3);

    // Every hunt is a draw per participant. A long dry spell ends after
    // seven finds or three for the king. Stable across server restarts.
    public bool PearlDrop(long hero,int count,int tick=0)
    {
        if(Beast==Kind.Iria)return true;
        if(count>=(Beast==Kind.Willow?3:7))return true;
        uint seed=unchecked((uint)tick*236887691u+(uint)hero*982451653u+(uint)Id*2246822519u+(uint)count*2654435761u);
        var die=new Random((int)(seed>>1)).Next(100);
        return die<(Beast==Kind.Willow?32:10)+3*(count-1);
    }
}
public sealed record FindEntry(int Count,V First,int PearlAt=0);
public sealed class Pouch
{
    public Dictionary<Trinket,FindEntry> Items {get;set;}=[];
    public Trinket Worn {get;set;}
    public Trinket Wisp {get;set;}
    public Trinket Latest {get;set;}
    public bool Has(Trinket id,bool pearl=false)=>Items.TryGetValue(id,out var entry) &&
        (!pearl || entry.PearlAt>0);
    public bool Valid()=>Items!=null && Items.All(pair=>Keepsake.Get(pair.Key)!=null &&
        pair.Value is {Count:>0,PearlAt:>=0} e && e.PearlAt<=e.Count && float.IsFinite(e.First.LengthSquared())) &&
        (Latest==Trinket.None || Has(Latest)) && (Worn==Trinket.None || Has(Worn)) && (Wisp==Trinket.None || Has(Wisp,true));
}

// Short-lived, private flight from the beast to the hunter. Several beasts
// can die on one tick. Their deposits are already complete when this is sent.
public sealed record Pickup(int Tick,int Unit,V From,Trinket Id,int Count,bool Pearl,bool Auto);
public sealed partial class Realm
{
    void Gather(Player p,Unit animal)
    {
        var gift=Keepsake.From(animal.Kind);
        if(gift==null)return;
        var bag=p.Data.Bag;
        bool first=bag.Items.Count==0;
        var id=gift.Id;
        if(!bag.Items.TryGetValue(id,out var entry))entry=new(0,animal.At);
        int n=(int)Math.Min(int.MaxValue,(long)entry.Count+1);
        bool pearl=entry.PearlAt==0 && gift.PearlDrop(p.Data.Id,n,Time);
        bag.Items[id]=entry with{Count=n,PearlAt=pearl?n:entry.PearlAt};
        bag.Latest=id;
        if(first)bag.Worn=id;
        if(p.Pickups.Count>=12)p.Pickups.RemoveAt(0);
        p.Pickups.Add(new(Time,animal.Id,animal.At,id,n,pearl,first));
    }

    void Wear(Player p,Request r)
    {
        if(p.Bot || p.InBattle || r.Id is <0 or >1 || r.Index is <0 or >255)return;
        bool spirit=r.Id==1;
        var bag=p.Data.Bag;
        var id=(Trinket)r.Index;
        if(id!=Trinket.None && !bag.Has(id,spirit))return;
        if(id==(spirit?bag.Wisp:bag.Worn))return;
        if(spirit)bag.Wisp=id;else bag.Worn=id;
        var gift=Keepsake.Get(id);
        p.Say(Time,spirit?gift==null?"Der Tiergeist ruht":gift.Spirit+" begleitet dich":
            gift==null?"Andenken abgelegt":gift.Name+"   ·   Angelegt",107);
        Change(spirit?"wisp":"wear",p.Data.Id);
    }

    static void WalkWith(Player p,int now)
    {
        var u=p.Body;
        if(u.Input.Attack || u.Input.Cast!=Slot.None || u.Input.Drawing || !u.Action.Ready ||
            u.InCombat(now) || p.Data.VeilUntil>now || u.NoticeScale==0)return;
        switch(p.Data.Bag.Worn)
        {
            case Trinket.Tusk when Keepsake.Road(u.At):
                u.TravelBoost=MathF.Max(u.TravelBoost,1.14f);break;
            case Trinket.Pebble when Province.Ford(u.At):u.Stride=1;break;
            case Trinket.Pebble when Keepsake.Waterside(u.At):
                u.TravelBoost=MathF.Max(u.TravelBoost,1.22f);break;
            case Trinket.Root:u.NoticeScale=.75f;break;
        }
    }
}
