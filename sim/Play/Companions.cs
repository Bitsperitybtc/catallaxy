#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using V=System.Numerics.Vector2;

namespace Catallaxy.World;

public sealed partial class Realm
{
    public bool GuideSolo;
    readonly Queue<int> helpersWanted=[];
    public Player? Follower(Player leader)=>Players.GetValueOrDefault(leader.Aide);
    void Recruit(Player p)
    {
        if(p.Bot || p.InBattle || !p.Online)return;
        if(Follower(p) is Player old)
        {
            if(old.Online)
            {
                Leave(old);p.Say(Time,"Deine Begleitung wartet im Dorf");
                return;
            }
            old.Online=true;old.Body.Hidden=false;old.Body.At=p.Body.At;
            old.LastPacket=Time;old.Ack=0;old.Body.Action=default;
        }
        else
        {
            var kind=p.Body.Kind==Kind.Iven?Kind.Kael:Kind.Iven;
            var bot=Enter(Guid.NewGuid().ToString("N"),kind+" Bot",kind,true);
            bot.Data.Experience=720;bot.Data.Learned=63;bot.Data.WorldSkills=7;
            bot.Body.Build=bot.Data.Build=Loadout.Template(0);
            p.Aide=bot.Body.Id;bot.Leader=p.Body.Id;
            bot.Body.Companion=true;
        }
        var a=Follower(p)!;
        a.Body.At=a.Body.Prev=Terrain.Path(a.Body,p.Body.At,p.Body.At+new V(-1.04f,1.9f));
        a.Trail.Clear();
        a.Call=0;
        a.Body.Safe=Time+34;
        p.Say(Time,a.Data.Name+" begleitet dich   ·   H für Hilfe",213);
    }
    void Assist(Player p,int slot)
    {
        if(p.Bot || !Peace(p) || p.InBattle)return;
        if(slot<0)
        {
            if(Province.Refuge(p.Body.At))helpersWanted.Enqueue(p.Body.Id);
            else p.Say(Time,"Am Wegstein die Begleitung wechseln");
            return;
        }
        if(Follower(p) is not {Online:true} bot || slot>2)return;
        if(!Peace(bot)){p.Say(Time,"Deine Begleitung ist noch im Kampf");return;}
        int delay=bot.Data.Services[slot]-Time;
        if(delay>0){p.Say(Time,$"Erneut bereit in {(delay+59)/60} s");return;}
        if(bot.Body.Kind==Kind.Kael && slot==2 && Province.ClosestSpan(bot.Body.At)<0)
        {p.Say(Time,"Kael braucht die Eisenringe am Ufer");return;}
        bot.Call=slot;bot.WaitFor=Time+180;
        p.Say(Time,"Gerufen   ·   "+bot.Body.Kit!.Travel[slot].Name);
    }
    void Follow(Player bot)
    {
        if(bot.InBattle || !Players.TryGetValue(bot.Leader,out var leader) || !leader.Online)return;
        var u=bot.Body;var host=leader.Body;
        if(leader.InBattle){u.Hidden=true;return;}
        if(u.Hidden){u.Hidden=false;u.At=host.At;}
        bool MayFollow()=>Lake.Below(host.At)?Terrain.CanStand(host.At) && !song.Active:Landing(host.At);
        if(!u.Alive)
        {
            if(Time-u.LostAt>330 && Peace(leader) && MayFollow())
                u.Reset(host.At,Time,false);
            return;
        }
        Order input=default;
        Request task=default;
        if(!host.Alive || bot.Crossing!=null)return;
        float gap=V.Distance(u.At,host.At);
        if(bot.ReturnReady && Province.Zone(u.At)==Region.Town && Province.Zone(host.At)!=Region.Town &&
           Offers.Any(o=>o.Owner==host.Id && o.Kind==Service.Portal && o.End>Time))return;
        if(gap>25 || Province.Zone(u.At)!=Province.Zone(host.At) && Math.Abs(host.At.Y-u.At.Y)>60)
        {
            // The helper has no inventory, exploration unlocks or authority over
            // the traveller. Catch up only when the leader is safely across.
            if(Peace(leader) && MayFollow() && !u.InCombat(Time))
            {
                u.At=Terrain.Path(u,host.At,host.At-new V(1.61f,0));u.Input=default;
                bot.Casting=null;bot.Trail.Clear();
            }
            return;
        }
        Unit? enemy=null;
        float nearest=float.MaxValue;
        foreach(var f in Fauna)
        {
            if(!f.Alive || !u.Owns(f.Target) && !host.Owns(f.Target) && !(host.Owns(f.Slayer) && f.InCombat(Time)))continue;
            var dist=V.Distance(f.At,host.At);
            if(dist>15 || dist>nearest || !Sim.Sight(u,f))continue;
            nearest=dist;enemy=f;
        }
        if(Dungeon is {Active:true} f2 && f2.Party.Contains(bot) && !f2.Founder.Invulnerable)enemy=f2.Founder;
        if(song.Phase==Tide.Gills && Iria is {Alive:true} fish && Lake.InPool(host.At) && Lake.AtRope(u.At))enemy=fish;
        if(enemy!=null && (enemy.InCombat(Time) || enemy.Hp<enemy.MaxHp))
        {
            input=Tactics.Fight(Sim,u,enemy,1);
            bot.Trail.Clear();
        }
        else if(bot.Casting==null)
        {
            if(u.Kind==Kind.Kael && !bot.FirstAid && Time-bot.JoinedAt>75 && gap<3.6f)
            {
                bot.FirstAid=true;bot.Call=0;bot.WaitFor=Time+220;
            }
            if(u.Kind==Kind.Iven && host.At.X>130 && !bot.ReturnReady &&
                leader.Data.Bestiary.TryGetValue(Kind.Willow,out var diary) && diary.Kills>0 && Peace(leader) && Peace(bot))
            {
                bot.ReturnReady=true;bot.Call=0;bot.WaitFor=Time+360;
            }
            if(bot.EscortEnd<=Time && bot.Data.Memories.Count==0 && Peace(bot) &&
                Offers.FirstOrDefault(o=>o.Owner==host.Id && o.Kind==Service.Guide && o.Near(u.At)) is Offer guide)
            {
                if(bot.Preview==guide.Id)
                {task=new(Verb.Accept,guide.Id);bot.Data.Memories.Add("Geleit");}
                else task=new(Verb.Inspect,guide.Id);
            }
            else if(u.Kind==Kind.Kael && !bot.ReturnReady && host.At.X>130 &&
                Offers.FirstOrDefault(o=>o.Owner==host.Id && o.Kind==Service.Portal && o.Near(u.At)) is Offer arc &&
                arc.Stone==Stone.Town && Peace(bot))
            {
                if(bot.Preview==arc.Id && Time-arc.Started>196)
                {task=new(Verb.Accept,arc.Id);bot.ReturnReady=true;}
                else if(bot.Preview==0)task=new(Verb.Inspect,arc.Id);
            }
            else if(bot.WaitFor>Time && gap<3.4f && Peace(bot))
            {
                task=new(Verb.Service,0,bot.Call);bot.WaitFor=0;
            }
            else if(leader.Crossing==null)
            {
                if(Bellhouse.HouseAt(u.At)!=null || Bellhouse.HouseAt(host.At)!=null)
                {
                    bot.Trail.Clear();
                    input=new(Terrain.GuideVisitor(u,host.At,host.At)-u.At,host.At);
                }
                else if(gap<2.16f)bot.Trail.Clear();
                else
                {
                    if(bot.Trail.Count==0 || V.DistanceSquared(bot.LastPoint,host.At)>1)
                    {
                        bot.LastPoint=host.At;bot.Trail.Enqueue(host.At);
                    }
                    while(bot.Trail.TryPeek(out var point) &&
                        (bot.Trail.Count>28 || V.DistanceSquared(point,u.At)<1.17f))bot.Trail.Dequeue();
                    var dest=bot.Trail.TryPeek(out var next)?next:host.At;
                    if(gap>2.88f || host.Velocity!=default && gap>2.4f)input=new(dest-u.At,host.At);
                }
            }
        }
        Submit(bot,new(input with {Number=bot.Ack+1},task));
    }
}
