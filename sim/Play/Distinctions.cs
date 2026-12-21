#nullable enable
using System;
using System.Collections.Generic;
using System.Numerics;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.World;
public enum Feat:byte { None, Mason, Trail, Bronze }
public static class Distinctions
{
    public static string Title(Feat feat)=>feat switch {
        Feat.Mason=>"Steinläufer",Feat.Trail=>"Sternensucher",Feat.Bronze=>"Kaltgießer",_=>""
    };
    public static string Goal(Feat feat)=>feat switch {
        Feat.Mason=>"Zwischen zwei Schlägen",Feat.Trail=>"Drei Sterne im Nebel",Feat.Bronze=>"Kühle Hände",_=>""
    };
    public static int Best(this Character d,Feat feat)=>d.Records.GetValueOrDefault(Title(feat));
    public static string Duration(int ticks)=>ticks>0?$"{ticks/3600}:{ticks/60%60:00},{ticks%60*100/60:00}":"–";
    public static string Success(this Character d,Feat feat)=>d.Best(feat)>0?
        $"{d.Records.GetValueOrDefault("Siege-"+Title(feat))} ×   ·   Bestzeit {Duration(d.Best(feat))}":"Noch offen";
    public static int Stars(this Character d)=>BitOperations.PopCount((uint)d.Constellation);
    public static bool Mist(int time)=>Province.Sky(time,Region.Ridge)==Weather.Fog;
    public static V Star(int index,int time)
    {
        float orbit=time*.0127f+index*2;
        float x=875.5f+index*10.6f+2.07f*Sin(orbit);
        return Province.OnRoad(x,-11.31f+1.84f*Cos(orbit+index*.8f));
    }
}

public sealed partial class Realm
{
    bool Solo(Player p)=>!p.Bot && p.Online && p.Body.Alive && !p.InBattle && p.Group<0 && Follower(p) is not {Online:true};
    void FinishFeat(Player p,Feat feat,int started)
    {
        var d=p.Data;
        int ticks=Math.Max(1,Time-started);
        int prior=d.Best(feat);
        bool best=prior==0 || ticks<prior;
        string name=Distinctions.Title(feat);
        if(best)d.Records[name]=ticks;
        d.Records["Siege-"+name]=d.Records.GetValueOrDefault("Siege-"+name)+1;
        Change("feat",d.Id);
        p.Say(Time,$"{(prior==0?"Titel "+name:best?"Bestzeit":Distinctions.Goal(feat))}   ·   {Distinctions.Duration(ticks)}",290);
    }
    void ShowTitle(Player p,int index)
    {
        if(p.Bot || index<0 || index>(int)Feat.Bronze)return;
        Feat feat=(Feat)index;
        if(feat!=Feat.None && p.Data.Best(feat)==0){p.Say(Time,"Dieser Titel ist noch nicht freigespielt");return;}
        p.Data.Title=feat;Dirty=true;
    }
    void FollowStars(Player p)
    {
        var d=p.Data;
        if(!Solo(p)){p.Say(Time,"Die Spur kannst du auch ohne Gruppe oder Begleitung verfolgen.");return;}
        if(!Distinctions.Mist(Time))
        {
            p.Say(Time,$"Nebel über dem Grat in {Province.UntilFog(Time)} s   ·   Dann noch einmal lauschen",247);
            return;
        }
        d.StarBegin=Time;d.Constellation=0;Dirty=true;
        p.Say(Time,"Drei Spuren   ·   Folge dem Glitzern am Nordhang nach Osten",199);
    }
    void Pursuits(Player p)
    {
        var d=p.Data;
        if(!Solo(p))
        {
            if(d.Streak!=0 || d.StarBegin!=0)
            {d.Streak=d.StarBegin=d.Constellation=d.StreakStart=0;Dirty=true;}
            return;
        }
        if(d.StarBegin==0)return;
        if(!Distinctions.Mist(Time) || Time-d.StarBegin>3720 || Province.Zone(p.Body.At)!=Region.Ridge)
        {
            p.Say(Time,"Die Herde ist weitergezogen   ·   Beim nächsten Nebel erneut lauschen");
            d.Constellation=d.StarBegin=0;Dirty=true;return;
        }
        for(int i=0;i<3;i++)
        {
            if((d.Constellation&(1<<i))!=0)continue;
            var spot=Distinctions.Star(i,Time);
            if(V.DistanceSquared(spot,p.Body.At)>6.25f || !Terrain.Visible(p.Body.At,spot))continue;
            var ram=Page(p,Kind.Ram);
            ram.Seen=1;ram.Weathers|=1<<(int)Weather.Fog;
            d.Constellation|=1<<i;Dirty=true;
            if(d.Constellation!=7)p.Say(Time,$"Sternenherde   ·   {d.Stars()} von 3 gefunden",136);
            else
            {
                FinishFeat(p,Feat.Trail,d.StarBegin);d.StarBegin=d.Constellation=0;
                d.Memories.Add("Sternenherde");
            }
        }
    }

    // Only the participant who actually fought a guardian can advance the
    // solo streak. A shared kill or a clean-up hit after being struck fails.
    readonly HashSet<(int Actor,int Guardian)> struck=[];
    void TrialBlow(Unit attacker,Unit victim)
    {
        if(attacker.Kind==Kind.Cairn && Players.TryGetValue(victim.Id,out var p))
        {
            struck.Add((victim.Id,attacker.Id));
            p.Data.Streak=p.Data.StreakStart=0;Dirty=true;
        }
        if(victim.Kind!=Kind.Cairn)return;
        int id=attacker.Pet?attacker.Owner:attacker.Id;
        if(Players.TryGetValue(id,out var source) && Solo(source) && source.Data.StreakStart==0)
            source.Data.StreakStart=Time;
    }
    void TrialKill(Player p,Unit victim,HashSet<int> participants)
    {
        if(victim.Kind!=Kind.Cairn)return;
        var d=p.Data;
        if(!Solo(p) || participants.Count!=1 || !participants.Contains(p.Body.Id) ||
            struck.Contains((p.Body.Id,victim.Id)))
        {
            d.Streak=d.StreakStart=0;
            return;
        }
        if(d.StreakStart==0)d.StreakStart=Time;
        if(++d.Streak<5){p.Say(Time,$"Steinhüter   ·   {d.Streak} von 5 ohne Treffer");return;}
        FinishFeat(p,Feat.Mason,d.StreakStart);
        d.Streak=d.StreakStart=0;
    }
}
