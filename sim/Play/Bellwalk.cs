#nullable enable
using System;
using V=System.Numerics.Vector2;

namespace Catallaxy.World;

// A note belongs to a place, not to an order in a quest. Its handle is
// independent of translated names and of the sorting in the atlas.
public sealed record FieldNote(string PlaceId,string Title,string Clue,string Story,string Way)
{
    public LandmarkPin Site {get;}=Array.Find(Bellvale.Places,x=>x.Id==PlaceId) is {Id:not null} pin?
        pin:throw new ArgumentException(PlaceId);
    public string Memory {get;}="bellvale/field/"+PlaceId;
    public bool Known(Character who)=>who.Memories.Contains(Memory);
}

public static class Bellwalk
{
    public static readonly FieldNote[] Leaves=[
        new("pollen","Honig zum Frühstück","Vom ersten Obstgarten nach Norden zu den bunten Dächern.",
            "Bei den Körben summt es im selben Takt wie an Tessas Mühlrad.",
            "Über den Rücken zu den Kaskaden."),
        new("harvest","Ein Rad zu wenig","Wo die Straße zwischen den Kornfeldern einen Knick macht.",
            "Ein Rad fehlt. Im Korn führt eine Spur runder Äpfel bis zum Schilf.",
            "Der Feldweg führt zur Blüteninsel."),
        new("spring","Aufwärts","Westlich der hohen Bögen endet ein Steg am weißen Fels.",
            "Neben dem Fall steigt Wasser auf. So weit oben wird die Stadt versorgt.",
            "Zurück zur Brücke, dann ostwärts."),
        new("bell","Ein Sprung im Blau","Über die östliche Brücke zum gepflasterten Kreis.",
            "Ein Bogen fehlt. Die Krabben tragen die Glasur auf ihren Scheren.",
            "Nach Süden zum Bach am Farntor."),
        new("isle","Licht im Laub","Geh vom Kranichkai am Westufer entlang zu den violetten Blüten.",
            "Unter dem Blütendach sitzen Lichter. Sie zucken wie die Vögel im Schilf.",
            "Nach Süden auf den äußeren Steg."),
        new("wreck","Ein halbes Schiff","Östlich der Reusen ragen Paddel aus dem Wasser.",
            "Das Rad steckt im Schlamm. Die alten Bohlen führen bis in den Wald.",
            "Der nordöstliche Weg führt zum Stamm."),
        new("log","Zimmer im Baum","Südlich der Farnlichtung liegt ein Stamm mit zwei Türen.",
            "Der Stamm ist innen hohl. Am anderen Ende riecht es schon nach Schilf.",
            "Südwestlich liegt das halbe Rad."),
        new("sill","Der letzte Pfeiler","Folge der Schlucht am Westufer der Weide nach Süden.",
            "Die Wurzeln halten zwei Ufer fest. Dazwischen rauscht nur noch der Fluss.",
            "Die ganze Brücke liegt im Norden.")
    ];

    public static FieldNote? Nearby(V at,float range)
    {
        if(at.X>=Bellvale.Join || !Lake.Surface(at))return null;
        foreach(var note in Leaves)
            if(V.DistanceSquared(at,note.Site.At)<=range*range)return note;
        return null;
    }
}
