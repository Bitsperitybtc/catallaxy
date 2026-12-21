#nullable enable
using System;
using System.Linq;
using V=System.Numerics.Vector2;

namespace Catallaxy.World;
public enum Audience:byte { Nearby,Party,Guild,Company }
public record Post(int Tick,Audience To,int Sender,string Name,string Body);
public record Marker(int Sender,V At,int Until,string Label);
public record GuildCard(string Name,long Head,int Members,string Leader);

public sealed partial class Realm
{
    public GuildCard[] Directory()=>Data.Guilds.Select(pair=>
    {
        var head=Data.Heroes.Values.FirstOrDefault(x=>x.Id==pair.Value);
        return new GuildCard(pair.Key,pair.Value,Data.Heroes.Values.Count(x=>x.Guild==pair.Key),head?.Name??"");
    }).OrderBy(x=>x.Name,StringComparer.Ordinal).ToArray();

    static bool Reaches(Player writer,Player target,Audience to)
    {
        if(!target.Online || target.Bot || writer.InBattle!=target.InBattle)return false;
        if(writer.InBattle && writer.Body.Side!=target.Body.Side)return false;
        return to switch {
            Audience.Party=>writer.ActiveGroup>=0 && writer.ActiveGroup==target.ActiveGroup,
            Audience.Guild=>writer.Data.Guild.Length>0 && writer.Data.Guild==target.Data.Guild,
            Audience.Company=>writer.InBattle,
            _=>V.DistanceSquared(writer.Body.At,target.Body.At)<33*33
        };
    }

    // Only the recipient's private state contains these messages. There is no
    // persistent chat history, and joining a guild doesn't expose past posts.
    void Tell(Player p,Request r)
    {
        if(p.SocialNext>Time || r.Index is <0 or >3)return;
        var body=Clean(r.Text??"",118);
        if(body=="")return;
        var to=(Audience)r.Index;
        if(!Reaches(p,p,to)){p.Say(Time,"Dieser Kanal steht gerade nicht zur Verfügung");return;}
        var post=new Post(Time,to,p.Body.Id,p.Data.Name,body);
        foreach(var q in Players.Values)
            if(Reaches(p,q,to))
            {
                if(q.Posts.Count==14)q.Posts.RemoveAt(0);
                q.Posts.Add(post);
            }
        p.SocialNext=Time+34;
    }
    void Signal(Player p,V at)
    {
        bool siege=p.InBattle && Match?.Fort!=null;
        if(p.PingNext>Time || !p.Body.Alive || !Terrain.CanStand(at) ||
           (siege?!Chart.SamePage(p.Body.At,at):V.DistanceSquared(at,p.Body.At)>36*36))return;
        if(siege)
        {
            Match!.Rally(p,at,Time);
            p.Say(Time,"Signal für Trupp "+Siege.Squad(p.Seat/4)+"   ·   18 Sekunden",85);
        }
        var to=p.InBattle?Audience.Company:p.Group>=0?Audience.Party:Audience.Nearby;
        foreach(var q in Players.Values)
        {
            if(!Reaches(p,q,to))continue;
            q.Markers.RemoveAll(m=>m.Sender==p.Body.Id);
            if(q.Markers.Count==6)q.Markers.RemoveAt(0);
            q.Markers.Add(new(p.Body.Id,at,Time+360,p.Data.Name));
        }
        p.PingNext=Time+56;
    }

    void Guild(Player p,Request r)
    {
        var d=p.Data;
        if(!Peace(p)){p.Say(Time,"Außerhalb des Kampfes möglich");return;}
        string requested=Clean(r.Text??"",21);
        if(r.Verb==Verb.Transfer)
        {
            if(d.Guild=="" || !Data.Guilds.TryGetValue(d.Guild,out long chief) || chief!=d.Id ||
                !Players.TryGetValue((int)r.Id,out var other) || other.Data.Guild!=d.Guild || other.Bot || !other.Online)return;
            Data.Guilds[d.Guild]=other.Data.Id;Change("leader",other.Data.Id);
            other.Say(Time,"Du leitest jetzt "+d.Guild);p.Say(Time,"Leitung übergeben");return;
        }
        if(r.Verb==Verb.QuitGuild)
        {
            if(d.Guild=="")return;
            if(Data.Guilds[d.Guild]==d.Id)
            {
                var member=Data.Heroes.Values.FirstOrDefault(x=>x.Id!=d.Id && x.Guild==d.Guild);
                if(member!=null)Data.Guilds[d.Guild]=member.Id;
                else
                {
                    Data.Guilds.Remove(d.Guild);
                    if(Data.Defenders==d.Guild)Data.Defenders="";
                }
            }
            d.Guild="";
            p.Posts.RemoveAll(x=>x.To==Audience.Guild);
            Change("leave-guild",d.Id);p.Say(Time,"Gilde verlassen");return;
        }
        if(d.Guild!="" || requested.Length<2){p.Say(Time,"Für eine eigene Gilde mindestens zwei Zeichen eingeben");return;}
        if(r.Verb==Verb.CreateGuild)
        {
            if(Data.Guilds.Keys.Any(x=>x.Equals(requested,StringComparison.OrdinalIgnoreCase)))
            {p.Say(Time,"Diesen Namen gibt es schon");return;}
            Data.Guilds.Add(requested,d.Id);d.Guild=requested;Change("guild",d.Id);
            p.Say(Time,"Du leitest "+requested);
        }
        if(r.Verb==Verb.JoinGuild && Data.Guilds.ContainsKey(requested))
        {
            d.Guild=requested;Change("join-guild",d.Id);p.Say(Time,"Willkommen bei "+d.Guild);
        }
    }

    bool Community(Player p,Request r)
    {
        if(p.Bot)return false;
        switch(r.Verb)
        {
            case Verb.Chat:Tell(p,r);break;
            case Verb.CreateGuild:case Verb.JoinGuild:case Verb.QuitGuild:case Verb.Transfer:Guild(p,r);break;
            case Verb.Voices:
                if(r.Index==-2)StopSinging(p);
                else if(r.Index is >=-1 and <=2 && p.VoiceNext<=Time && Peace(p) &&
                    Find(p,r.Id) is {Kind:Service.Chorus} o)Sing(p,o,r.Index);
                break;
            case Verb.Ping:Signal(p,r.Aim);break;
            case Verb.Pin:
                Signal(p,r.Aim);
                if(!p.InBattle)return false;
                break;
            default:return false;
        }
        return true;
    }
}
