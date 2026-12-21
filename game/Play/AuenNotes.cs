#nullable enable
using System;
using Catallaxy.World;
using Godot;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;
internal partial class Overlay
{
    // Doors, allies and a live warning take precedence in Directions.
    // The local note follows the road, even on a level-one outing.
    internal (string Title,string Line)? AuenTip(Character d)
    {
        var p=Me.At;
        bool Near(V at,float range)=>V.DistanceSquared(at,p)<range*range;
        if(Near(Bellvale.Mouth,12))
            return ("Der gebrochene Zulauf","Durch den dunklen Bogen zum See.");
        if(Near(Lake.MillBank,9))
        {
            if(d.Memories.Contains(Lake.Fold) && !Bellhouse.All[(int)HomeId.Mill].Knows(d))
                return ("Der erste Papierfisch","Zeig ihn Tessa in der Mühle.");
            if(d.Bag.Has(Trinket.Bell) && d.Bag.Worn!=Trinket.Bell)
                return ("Ein Ton vom Mühlrad",Keys.Label(Button.Pouch)+"   Die zweite Glocke anlegen.");
        }
        if(Bellwalk.Nearby(p,8.5f) is {} leaf)
            return leaf.Known(d)?(leaf.Site.Name,leaf.Way):(leaf.Site.Name,"Schau dich am Weg genauer um.");
        if(Near(Bellvale.Press,12))return ("Alte Kelter","Über die Terrassen zum Quellbruch.");
        if(Near(Bellvale.Jetty,13))return ("Kranichkai","Am Wasser entlang zum halben Rad.");
        if(Near(Bellvale.Forest.A,10))
            return ("Der Waldrand",Keys.Label(Button.Map)+"   Fernwege zeigt den Flüsterforst.");
        if(Near(Province.Place(Stone.Shrine).At,8))
            return ("Gezeitenschrein","Die Spur endet im Wasser.");
        if(Near(Province.Willow,11))
            return ("Revier des Weidenkönigs","Hinter dem Fächer folgt ein Hieb.");
        foreach(var g in Bellvale.Gates)
            if(Near(g.At,8))return (g.Name+"   ·   "+Bellvale.Name(g.Ward),GateClue(g.Ward));
        var ward=Bellvale.Part(p);
        if(ward==Ward.City)
        {
            if(Keepsake.Get(d.Bag.Latest) is {} prize)
            {
                var home=Bellhouse.All[(int)prize.House];
                if(!home.Knows(d))return (prize.Name,home.Room.Host+"  ·  "+home.Name);
                if(d.Bag.Wisp==Trinket.None && d.Bag.Has(prize.Id,true))
                    return (prize.Pearl,Keys.Label(Button.Pouch)+"   "+prize.Spirit+" rufen.");
            }
            if(d.Level>1)return null;
            if(Near(V.Zero,6.2f) && d.Memories.Count==0 && d.Bag.Latest==Trinket.None)
                return ("An der Windrose",(Keys.Profile==Profile.Mouse?"Rechtsklick":"WASD")+"   zum Laufen     "+Keys.Label(Button.Profile)+"   wechselt");
            if(p.Y< -11)return ("Weg zur Quelle","Dem Wasser durch das Nordtor folgen.");
            if(p.Y>11)return ("Unter den roten Dächern","Durchs Kranichtor zum Seeufer.");
            return ("Vier Wege aus der Stadt",Keys.Label(Button.Map)+"   Karte, Häuser und Entdeckungen");
        }
        if(d.Bag.Has(d.Bag.Latest) && d.Bag.Items.Count==1 && d.Level==1)
            return ("Dein erster Fund",Keys.Label(Button.Pouch)+"   Beutel und Wirkung ansehen");
        if(d.Level>1)return null;
        return ward switch
        {
            Ward.Orchard when p.Y>14=>("Durchs Korn","Im Südosten beginnt das Schilf."),
            Ward.Orchard when p.Y< -17=>("Bei den Bienen","Hinter den Terrassen liegt ein Steg."),
            Ward.Orchard=>("Apfelstieg","Die beiden Furchen führen zur Kelter."),
            Ward.Source when p.X< -17=>("Westlich der Quelle","Folge dem Stichweg zum Wasserfall."),
            Ward.Source when p.X>20=>("Am gebrochenen Bogen","Über die Brücke zum Scherbenhof."),
            Ward.Source=>("Am Aquädukt","Unter den Bögen bergauf zum See."),
            Ward.Reeds when p.X< -24=>("Im Westarm","Der Holzsteg führt durch die Blüten."),
            Ward.Reeds=>("Seidenschilf","Zum Kranichkai immer nach Süden."),
            _ when p.X<51=>("Bachotter am Ufer",Keys.Label(Button.AttackMove)+"   Angriff     "+Keys.Label(Button.Q)+"   zum Cursor"),
            _ when p.Y>23=>("Unter den Farnen","Im Süden liegt ein hohler Baum."),
            _ when p.X>111=>("Jenseits der Furt","Am Ostufer weiter zum Schrein."),
            _=>("Farnlichtung","Beobachte den Hut. Ziele auf die Landung.")
        };
    }
}
