#nullable enable
using System;
using System.Collections.Generic;
using static System.MathF;
using V=System.Numerics.Vector2;

namespace Catallaxy.World;
public record Species(int Life,float Radius,float Speed,float Notice,float Reach,float Area,
    int Windup,int Recover,int Wait,int Hit,int XP,string Habit,string Advice)
{
    public static readonly Dictionary<Kind,Species> All=new()
    {
        [Kind.Moss]=new(236,.56f,3.8f,5.1f,5.45f,1.58f,49,52,47,105,22,
            "Beim ersten Tropfen klappt sie den Hut auf. Dann niest sie.","Der Hut knickt ein. Seitlich aus dem Kreis und nach der Landung zurückschlagen."),
        [Kind.Otter]=new(211,.48f,4.2f,4.68f,6.51f,.906f,44,42,55,93,20,
            "Ein glatter Kiesel tanzt auf ihrer Nase, bevor sie abtaucht.","Das V verrät die Bahn. Quer zur Welle laufen, am anderen Ufer abfangen."),
        [Kind.Root]=new(322,.55f,3.8f,5.75f,6.78f,.48f,57,51,59,124,32,
            "Er tarnt sich als Baumstumpf, aber aus den Ohren sprießen Blätter.","Die Ranken wachsen quer über den Weg. Durch die grüne Lücke laufen."),
        [Kind.Moth]=new(288,.54f,3.54f,4.84f,7.44f,1.66f,58,50,53,98,30,
            "Er tanzt im Laternenlicht. Seine Augenflecken leuchten kurz vor dem Schlaflied.","Die Wolke zieht mit dem Wind. Seitlich vom Sternenstaub weglaufen."),
        [Kind.Stag]=new(472,.68f,4.31f,6.16f,7.4f,1.02f,56,54,76,151,43,
            "Er fegt sein Geweih an der Rinde alter Wegzeichen.","Vor einem Felsen aus der Bahn treten. Im Freien dreht er erneut ein."),
        [Kind.Cairn]=new(530,.79f,3.6f,6.19f,3.54f,1.98f,67,61,44,163,46,
            "Lose Steine wölben sich zu einem Bogen. Der Schlussstein schlägt Funken.","Vorne trägt er einen Panzer. Beim Ausholen den Rücken treffen."),
        [Kind.Ram]=new(433,.69f,4.29f,5.87f,7.66f,1.04f,48,44,74,129,42,
            "Die Herde springt von Kante zu Kante. Im Nebel tragen drei Tiere Sterne.","Zwei Anläufe. Erst der zweite stößt dich fort. Halt am Fels suchen."),
        [Kind.Matriarch]=new(2270,1.18f,4.13f,7.91f,8.48f,2.25f,65,56,48,194,134,
            "Unter den Hufen bebt die Erde und lockert Steine in den Hängen.","Von der Landung weglaufen. Auch hinter Felsen fällt Geröll."),
        [Kind.Newt]=new(359,.54f,3.98f,6.41f,7.53f,.86f,55,47,83,66,34,
            "Er ruht am Schlot. An seinen Zehen glüht Ruß.","Auf feuchtem Boden erlischt die Spur sofort. Den Lauf zum Wasser lenken."),
        [Kind.Founder]=new(1850,1.34f,0,15,15,2.27f,54,34,81,138,150,
            "Er hört auf den Klang des Gusses. Die Glocke zieht Ringe auf dem Boden.","In die Lücke laufen. Beide Ventile abwechselnd öffnen. Aus der Glut treten."),
        [Kind.Bumble]=new(172,.495f,3.98f,4.36f,5.27f,.743f,64,62,54,76,15,
            "Die Pollenbeutel werden schwer. Manchmal knickt dabei die Blüte um.","Der goldene Fächer zeigt den Windstoß. Seitlich vorbei und hinter sie laufen."),
        [Kind.Boar]=new(357,.719f,4.86f,6.17f,6.87f,1.043f,78,56,64,117,32,
            "Über den Borsten hält sich ein voller Obstkorb. In der Kurve fallen Äpfel.","Der Huf scharrt außen. Schneide die Kurve nach innen, bevor er losrennt."),
        [Kind.Crab]=new(331,.652f,3.38f,5.81f,4.56f,.981f,62,56,47,114,31,
            "Er sortiert Scherben nach Farben. Ein blaues Stück fehlt ihm selbst noch.","Stell dich zwischen die Scheren. Nach dem Schlag ist die Naht angreifbar."),
        [Kind.Heron]=new(266,.519f,3.83f,6.09f,6.24f,1.206f,52,53,69,83,27,
            "Auf einem Bein lockt er kleine Fische mit der Kehlleuchte an.","Verlasse den ersten Lichtring und bleib in Bewegung. Er sticht zweimal."),
        [Kind.Iria]=new(1440,1.67f,0,16,16,2.52f,71,41,98,157,118,
            "Die Glockenkarpfen tragen einen See aus blauen Scherben auf dem Rücken.","Der Furche ausweichen. Zum Rand und in die offene Scherbe. Dann seitlich an die Kiemen."),
        [Kind.Whale]=new(1,1,0,12,0,0,0,0,0,0,102,
            "Sein Schatten zieht über die Provinz. Über dem Grat singt er in drei Tönen.","Vom Bach zum Meer. Die Böen in den Senken abwarten, an den Steinen spielen."),
        [Kind.Willow]=new(1770,1.05f,3.45f,8.2f,8.86f,2.52f,68,59,47,181,99,
            "Blattwerk und Wurzelfächer wiegen sich im Wind. Die Krone erwacht zuerst.","Zwei Wurzelwände kreuzen sich. Durch beide Lücken laufen, dem Hieb ausweichen.")
    };
    public static Species Get(Kind kind)=>All[kind];
}

public sealed partial class Realm
{
    public readonly List<Unit> Fauna=[];
    readonly Dictionary<int,HashSet<int>> helpers=[];
    public Unit PlaceBeast(Kind kind,V position,bool passive=false)
    {
        var spec=Species.Get(kind);
        if(!Province.Open(position))throw new ArgumentException($"Blocked den {kind}: {position}");
        var u=Sim.Spawn(kind,20,position);
        u.Awake=true;u.Passive=passive;u.Face=Battle.Normal(new(-.42f,1),V.UnitY);
        u.MaxHp=u.Hp=spec.Life;u.Speed=spec.Speed;u.Radius=spec.Radius;
        Fauna.Add(u);helpers[u.Id]=[];
        return u;
    }

    public void SeedProvince()
    {
        if(Fauna.Count!=0)return;
        PlaceBeast(Kind.Otter,Observation.Nest(Kind.Otter));
        PlaceBeast(Kind.Otter,new(39,-7),true).Patrol=new(0,3.8f);
        PlaceBeast(Kind.Moss,Observation.Nest(Kind.Moss));
        PlaceBeast(Kind.Moss,new(56,-10),true);
        PlaceBeast(Kind.Moss,new(83,1.1f));
        PlaceBeast(Kind.Moss,new(83.6f,-.79f));
        PlaceBeast(Kind.Moss,new(96,11.3f)).Patrol=new(5.62f,-.21f);
        PlaceBeast(Kind.Root,Observation.Nest(Kind.Root));
        PlaceBeast(Kind.Root,new(114,11.2f)).Burrow=true;
        PlaceBeast(Kind.Willow,Province.Willow);
        PlaceBeast(Kind.Moth,Observation.Nest(Kind.Moth));
        PlaceBeast(Kind.Moth,Province.OnRoad(235,-7)).Patrol=new(3.1f,2);
        PlaceBeast(Kind.Moth,Province.OnRoad(274,1.74f));
        PlaceBeast(Kind.Stag,Observation.Nest(Kind.Stag));
        PlaceBeast(Kind.Stag,Province.OnRoad(373,2.3f));
        PlaceBeast(Kind.Moth,Province.OnRoad(398,-.64f));
        PlaceBeast(Kind.Root,Province.OnRoad(417,10.6f)).Burrow=true;
        PlaceBeast(Kind.Stag,Province.OnRoad(468,-1.62f));
        PlaceBeast(Kind.Moth,Province.OnRoad(514,-6.22f),true).Patrol=new(5.5f,-2.93f);
        PlaceBeast(Kind.Moth,Province.OnRoad(535,2.2f));
        PlaceBeast(Kind.Cairn,Observation.Nest(Kind.Cairn));
        PlaceBeast(Kind.Cairn,Province.OnRoad(630,1.38f));
        PlaceBeast(Kind.Ram,Observation.Nest(Kind.Ram));
        PlaceBeast(Kind.Ram,Province.OnRoad(703,-11.55f));
        PlaceBeast(Kind.Root,Province.OnRoad(737,-8.7f)).Burrow=true;
        PlaceBeast(Kind.Cairn,Province.OnRoad(762,-1.08f));
        PlaceBeast(Kind.Ram,Province.OnRoad(785,-.42f));
        PlaceBeast(Kind.Cairn,Province.OnRoad(844,2.35f));
        PlaceBeast(Kind.Ram,Province.OnRoad(871,8),true).Patrol=new(5.3f,-1.13f);
        PlaceBeast(Kind.Matriarch,Observation.Nest(Kind.Matriarch));
        PlaceBeast(Kind.Cairn,Province.OnRoad(964,.81f));
        PlaceBeast(Kind.Ram,Province.OnRoad(1055,2.76f));
        PlaceBeast(Kind.Cairn,Province.OnRoad(1126,-.61f),true);
        PlaceBeast(Kind.Moss,Windshift.Den,true);
        foreach(var den in Bellvale.Dens)PlaceBeast(den.Animal,den.At,den.Grazing).Patrol=den.Roam;
    }

    RecordBook Page(Player p,Kind kind)
    {
        if(!p.Data.Bestiary.TryGetValue(kind,out var page))p.Data.Bestiary[kind]=page=new();
        return page;
    }
    readonly Dictionary<int,(int Player,int Due)> threatened=[];
    void Hurt(Unit attacker,Unit victim,int amount)
    {
        TrialBlow(attacker,victim);
        if(attacker.Awake && threatened.TryGetValue(attacker.Id,out var goal) && victim.Id==goal.Player)
            threatened.Remove(attacker.Id);
        if(victim.Awake && helpers.TryGetValue(victim.Id,out var participants))
        {
            int id=attacker.Pet?attacker.Owner:attacker.Id;
            if(Players.ContainsKey(id))participants.Add(id);
        }
    }

    void Wildlife()
    {
        foreach(var npc in Fauna)
        {
            if(npc.Hidden)continue;
            var assist=helpers[npc.Id];
            if(npc.Action.Start==Time && npc.Action.Slot!=Slot.None && !ValeHunts.Echo(npc))
                threatened[npc.Id]=(npc.Action.Target,npc.Action.Impact+(ValeHunts.After(npc)));
            if(threatened.TryGetValue(npc.Id,out var hazard) && (hazard.Due<=Time || !npc.Alive))
            {
                threatened.Remove(npc.Id);
                if(Players.TryGetValue(hazard.Player,out var defender) && defender.Body.Alive &&
                    V.DistanceSquared(defender.Body.At,npc.At)<169)
                {
                    var page=Page(defender,npc.Kind);
                    page.Counters++;Dirty=true;
                    if(page.Counters==1)defender.Say(Time,"Abgewehrt   ·   "+npc.Name,94);
                }
            }
            if(!npc.Alive)
            {
                if(npc.LostAt==Time)
                {
                    foreach(var p in Players.Values)
                    {
                        if(!p.Online || p.Bot || p.InBattle || V.DistanceSquared(npc.At,p.Body.At)>27*27)continue;
                        bool earned=assist.Contains(p.Body.Id) || assist.Contains(p.Aide);
                        if(!earned && p.Group>=0)foreach(var id in assist)
                        {
                            if(Players.TryGetValue(id,out var mate) && mate.Group==p.Group){earned=true;break;}
                        }
                        if(!earned)continue;
                        var page=Page(p,npc.Kind);
                        page.Seen=1;page.Kills++;
                        int xp=Species.Get(npc.Kind).XP;
                        p.Say(Time,$"{npc.Name}   ·   +{xp} EP   ·   {page.Kills} im Bestiarium");
                        Gather(p,npc);
                        Advance(p,xp);
                        TrialKill(p,npc,assist);
                        Change("beast",p.Data.Id);
                    }
                    assist.Clear();
                    if(npc.Kind==Kind.Cairn)struck.RemoveWhere(x=>x.Guardian==npc.Id);
                }
                if(npc.Kind==Kind.Newt && Dungeon!=null)continue;
                if(Time-npc.LostAt>=(npc.Elite?3600:1560))npc.Reset(npc.Home,Time,true);
                continue;
            }
            if(npc.Target<0 && npc.Hp==npc.MaxHp)
            {
                assist.Clear();
                if(npc.Kind==Kind.Cairn && struck.Count>0 && !npc.InCombat(Time))
                    struck.RemoveWhere(x=>x.Guardian==npc.Id);
            }
            if((Time+npc.Id)%24!=0)continue;
            foreach(var p in Players.Values)
            {
                if(!p.Online || p.Bot || p.InBattle || !p.Body.Alive ||
                    V.DistanceSquared(npc.At,p.Body.At)>11*11 || !Sim.Sight(p.Body,npc))continue;
                var page=Page(p,npc.Kind);
                int weather=1<<(int)Province.Sky(Time,Province.Zone(npc.At));
                if((page.Weathers&weather)==0){page.Weathers|=weather;Dirty=true;}
                if(!page.Wind && Windshift.Sees(p.Body,npc,Time))
                {
                    page.Wind=true;
                    Change("wind",p.Data.Id);
                    p.Say(Time,"Notiert   ·   Die Mooskappe im Wind");
                }
                if(page.Seen==0)
                {
                    page.Seen=1;
                    Change("observation",p.Data.Id);
                    if(!npc.InCombat(Time) && !p.Body.InCombat(Time))p.Say(Time,$"Entdeckt   ·   {npc.Name}   ·   N für das Bestiarium");
                }
            }
        }
    }
}
