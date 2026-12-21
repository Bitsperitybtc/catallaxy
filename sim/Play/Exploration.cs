#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.World;
public record Beacon(Site Where,int From,int End,string By,string With="");

public sealed partial class Realm
{
    public readonly List<Beacon> Activity=[];

    void Geography()
    {
        if(Activity.Count>0)Activity.RemoveAll(b=>b.End<=Time);
    }
    void FindSecrets(Player p)
    {
        if(p.Bot || p.InBattle || !p.Body.Alive)return;
        if(Bellwalk.Nearby(p.Body.At,3.8f) is {} note && p.Data.Memories.Add(note.Memory))
        {
            p.Say(Time,note.Title+"   ·   Entdeckung auf der Karte",206);
            Change("memory",p.Data.Id);
        }
        foreach(var site in Province.Sites)
        {
            if(!site.Hidden || !site.Close(p.Body.At) || V.DistanceSquared(site.At,p.Body.At)>6.25f)continue;
            if(!p.Data.Memories.Add(Province.Memory(site.Id)))continue;
            p.Say(Time,site.Name+"   ·   Entdeckung auf der Karte",206);
            Change("memory",p.Data.Id);
        }
    }

    public static string ClosedRoad(Character d,Site site)=>site switch {
        Site.MoonGate or Site.GladeGate when !d.Memories.Contains("Hirschpfad")=>
            "Am Geweih der Hüterin nördlich des Waldpfads beginnt eine Spur.",
        Site.VillageRail when !d.Visited.Contains(Stone.Ridge)=> "Die Bergfahrt wird oben am Schiefergrat freigeschaltet.",
        _=>""
    };
    void Visit(Player p,Request r)
    {
        long previous=p.Preview;p.Preview=0;
        if(!Province.Arrival(r.Id,out var stop))return;
        if(!Peace(p) || p.Casting!=null || !stop.Close(p.Body.At))
        {p.Say(Time,"Erst in Ruhe am Ziel ankommen");return;}
        var key=stop.Id;
        if(key is Site.Fort or Site.Return){TakePass(p,r,stop,previous);return;}
        if(key==Site.Lift){Lift(p,r,previous);return;}
        if(key==Site.Song)
        {
            if(Dungeon!=null && r.Verb==Verb.Visit)HandleFurnace(p,new(Verb.Operate,Dungeon.Id,(int)Handle.Listen));
            return;
        }
        string why=ClosedRoad(p.Data,key);
        if(why!=""){p.Say(Time,why);return;}
        if(Province.Shortcut(key))
        {
            if(r.Verb==Verb.Visit){p.Preview=r.Id;p.PreviewUntil=Time+660;return;}
            if(previous!=r.Id || p.PreviewUntil<=Time){p.Say(Time,"Reiseziel erneut prüfen");return;}
            if(Travel(p,Province.Destination(key)))p.Say(Time,stop.Name+"   ·   Ziel erreicht");
            return;
        }
        if(r.Verb!=Verb.Visit || p.NextUse>Time)return;
        p.NextUse=Time+80;
        var name=p.Data.Name;
        var old=Activity.FirstOrDefault(b=>b.Where==key);
        bool paired=old!=null && old.By!=name && old.With=="";
        if(paired)
        {
            int k=Activity.IndexOf(old!);
            Activity[k]=old! with {With=name,End=Time+900};
            long eventId=Data.Id();
            Data.Add(eventId,stop.Name,old!.By+" und "+name+" haben hier gemeinsam eine Spur hinterlassen.");
            Change("gather",p.Data.Id,eventId);
        }
        else if(old==null)Activity.Add(new(key,Time,Time+1230,name));
        if(Province.Campfire(key))
        {
            p.Gesture=Gesture.Sit;p.GestureStart=Time;p.GestureEnd=Time+1600;
        }
        if(key==Site.Quarry){FollowStars(p);return;}
        if(key==Site.Antlers && p.Data.Memories.Add("Hirschpfad"))Change("forest-path",p.Data.Id);
        p.Say(Time,paired?"Gemeinsam mit "+old!.By+"   ·   "+stop.Name:
            key==Site.Antlers?"Wurzelpfad entdeckt   ·   Beide Tore auf der Karte":stop.Hint,270);
    }
}
