#nullable enable
using System;
using System.IO;
using System.Linq;
using Catallaxy.World;
using V=System.Numerics.Vector2;

internal static partial class Checks
{
    static Loadout Studies(params (Art Art,int Rank)[] arts)
    {
        var kit=Sheet.Novice(Kind.Thessa);
        void Raise(Art art,int rank)
        {
            foreach(var (need,level) in Sheet.Spec(kit,art).Needs)Raise(need,level);
            if(kit.Rank(art)<rank)kit=kit.With(art,rank);
            if(!Sheet.Spec(kit,art).Passive && kit.Key(art)==Slot.None && Sheet.Veteran(Kind.Thessa).Key(art) is not Slot.None and var key && kit.On(key)==Art.None)kit=kit.Put(key,art);
        }
        foreach(var (art,rank) in arts)Raise(art,rank);
        Test(kit.Valid(),"test sheet "+kit);
        return kit;
    }
    static Loadout Key(Loadout kit,Art art)=>kit.Put(Slot.D,art);
    static Field? Standing(Trial t,Element e)=>t.Sim.Fields.Find(f=>f.Kind==FieldKind.Essence && f.Element==e && !f.Flipped && f.Active(t.Sim.Now));
    static Trial Mage(Loadout kit,float range=5)
    {
        var t=new Trial(Kind.Thessa,kit,range);
        t.Victim.NextThink=int.MaxValue;t.Hero.CritMeter=0;
        return t;
    }

    // Holds a key for so many ticks and lets go at the aim.
    static void Charge(Trial t,Slot slot,int ticks,V aim,V? from=null)
    {
        for(int i=0;i<ticks;i++)
        {
            t.Hero.Input=new(default,i==0?from??aim:aim,Number:t.Sim.Now+1,Held:slot);t.Sim.Advance();
        }
        t.Press(slot,aim);
    }
    static Field? Lying(Trial t,FieldKind kind)=>t.Sim.Fields.Find(f=>f.Kind==kind && f.Active(t.Sim.Now));
    static bool Seen(Trial t,Spark spark,int ticks)
    {
        bool seen=false;
        for(int i=0;i<ticks;i++){t.Wait(1);seen|=t.Sim.Events.Any(e=>e.Spark==spark);}
        return seen;
    }

    public static void ElementTests()
    {
        int start=checks;
        ElementSheet();
        Rails();
        Grades();
        Beasts();
        Charging();
        Lances();
        Waters();
        Rivers();
        Stones();
        Gusts();
        Walls();
        Orbs();
        Gales();
        Flames();
        Bolts();
        Vortices();
        Shells();
        Blessings();
        Concords();
        HomingShots();
        ElementsTravel();
        Console.WriteLine($"OK  {checks-start} Thessa checks");
    }
    // What no number in the table may break.
    static void Rails()
    {
        Test(Battle.JetDelay>=22 && Battle.StoneDelay>=22 && Battle.ShockDelay>=22 && Battle.SoakTime>=22 && Battle.ConcordTime>=60,"hard hits warn");
        Test(Battle.JetLift+Battle.FreezeTime/2+Battle.ShockHold/4<=90,"no chain holds longer than a second and a half");
        foreach(var art in ElementBook.Arts.Select((a,i)=>(Spec:a,Art:(Art)i)).Where(a=>!a.Spec.Passive))
        {
            var row=MageTable.Row(art.Art);
            for(int n=1;n<10;n++)
                Test(row.Rest.At(n+1)>0 && (row.Power.At(n+1)>row.Power.At(n) || row.Rest.At(n+1)<row.Rest.At(n)) && row.Reach.At(n+1)>=row.Reach.At(n),$"every rank of {art.Spec.Name} is worth a point");
            Test(row.Cost>0 && row.Reach.At(10)<=12,"in bounds "+art.Spec.Name);
        }
    }
    // Shoves, cold and holds are three different things.
    static void Grades()
    {
        var t=new Trial(Kind.Kael);var v=t.Victim;v.NextThink=int.MaxValue;
        float before=v.At.X;
        t.Sim.Push(t.Hero,v,new(2,0));float first=v.At.X-before;before=v.At.X;
        t.Sim.Push(t.Hero,v,new(2,0));float second=v.At.X-before;
        Test(Math.Abs(first-2)<.01f && Math.Abs(second-1)<.01f && v.ControlHits==0 && v.Immune==0,"shoves lose reach and leave no immunity");
        t.Wait(Battle.ShoveMemory+1);before=v.At.X;t.Sim.Push(t.Hero,v,new(2,0));
        Test(Math.Abs(v.At.X-before-2)<.01f,"a rested shove has its reach back");
        for(int i=0;i<3;i++)t.Sim.Disable(t.Hero,v,40);
        Test(v.Immune>t.Sim.Now && !t.Sim.Push(t.Hero,v,new(2,0)),"three holds free somebody from everything");
        var u=t.Hero;float free=u.Pace(t.Sim.Now);
        foreach(byte step in new byte[]{1,2,3}){u.Chill=step;u.ChillEnd=t.Sim.Now+9;Test(Math.Abs(u.Pace(t.Sim.Now)/free-(1-.15f*step))<.001f,"cold step "+step);}
    }
    static void Beasts()
    {
        // A beast has to walk around a wall, and does.
        var sim=new Battle();
        var u=sim.Spawn(Kind.Thessa,1,default,Studies((Art.Rock,3)));u.Hp=u.MaxHp=9000;
        var beast=sim.Spawn(Kind.Willow,2,new(5,0));
        u.Input=new(default,new(2.6f,0),Slot.E);sim.Advance();u.Input=default;
        for(int i=0;i<30;i++)sim.Advance();
        var rock=sim.Fields.Find(f=>f.Kind==FieldKind.Boulder)!;
        rock.End=sim.Now;
        var wall=sim.Make(u,FieldKind.Essence,new(2.6f,-1.8f),new(2.6f,1.8f),.34f,900);
        wall.Sort=(byte)Element.Earth;wall.Move=V.UnitX;wall.Health=500;
        beast.At=beast.Home=new(4,0);beast.Awake=true;beast.Target=u.Id;
        bool crossed=false;float wide=0;V last=beast.At;
        for(int i=0;i<420;i++)
        {
            sim.Advance();
            crossed|=(last.X-2.6f)*(beast.At.X-2.6f)<0 && Math.Abs(beast.At.Y)<1.7f;
            wide=Math.Max(wide,Math.Abs(beast.At.Y));last=beast.At;
        }
        Test(!crossed && wide>1.7f,$"no beast walks through a wall, it goes around {wide}");
        Test(u.Hp<u.MaxHp,$"and arrives {beast.At} {u.At} {beast.Target} {beast.Hp} {beast.Action.Slot}");
    }
    static void Charging()
    {
        var t=Mage(Studies((Art.Ember,3)),6);int full=Battle.FullAt(t.Hero);
        float free=t.Hero.Pace(0);
        for(int i=0;i<20;i++){t.Hero.Input=new(V.UnitY,t.Victim.At,Held:Slot.Q);t.Sim.Advance();}
        Test(t.Hero.Holding==Slot.Q && Math.Abs(t.Hero.Pace(t.Sim.Now)/free-.7f)<.01f && t.Hero.At.Y>.8f,"walks while charging");
        float sp=t.Hero.Gauge;
        t.Hero.Input=new(default,t.Victim.At);t.Sim.Advance();
        Test(t.Hero.Holding==Slot.None && t.Hero.Gauge>=sp && t.Hero.Timers[(int)Slot.Q]<=t.Sim.Now,"a feint costs nothing");
        t.Hero.Input=new(default,t.Victim.At,Slot.Q,Charge:120);t.Sim.Advance();
        Test((t.Hero.Action.Charge&127)==0,"a client cannot claim a charge");
        t=Mage(Studies((Art.Ember,3)),6);
        for(int i=0;i<30;i++){t.Hero.Input=new(default,t.Victim.At,i==15?Slot.Dodge:Slot.None,Held:Slot.Q);t.Sim.Advance();}
        Test(t.Hero.Holding==Slot.Q && t.Sim.Now-t.Hero.DrawFrom>=29,"the gust keeps the charge");
        t.Sim.Disable(t.Victim,t.Hero,20);t.Hero.Input=new(default,t.Victim.At,Held:Slot.Q);t.Sim.Advance();
        Test(t.Hero.Holding==Slot.None,"a stun ends it");
        int Hit(int ticks){var m=Mage(Studies((Art.Ember,3)),6);Charge(m,Slot.Q,ticks,m.Victim.At);m.Wait(50);return 3000-m.Victim.Hp;}
        int tap=Hit(0),half=Hit(30),prompt=Hit(full+2),late=Hit(full+30);
        Test(tap<half && half<late && late<prompt,$"tap {tap} half {half} late {late} perfect {prompt}");
        Test(late<1.35f*2.1f*tap,"no charge is worth more than it should");
    }
    static void Lances()
    {
        int before=0;
        for(int n=1;n<=10;n++)
        {
            var t=Mage(Studies((Art.Ember,n)),8);t.Press(Slot.Q);t.Wait(40);
            int hit=3000-t.Victim.Hp;Test(hit>=before && hit>0,"tap "+n);before=hit;
            Test(t.Victim.Injured>t.Sim.Now,"burns");
            t=Mage(Studies((Art.Ember,n)),12.5f);t.Press(Slot.Q);t.Wait(50);Test(t.Victim.Hp==3000,"a tap stays short");
            t=Mage(Studies((Art.Ember,n)),11);var behind=t.Sim.Spawn(Kind.Trainer,2,new(11.9f,.2f));behind.NextThink=int.MaxValue;behind.At=new(8,0);
            Charge(t,Slot.Q,Battle.FullAt(t.Hero)+20,t.Victim.At);t.Wait(50);
            Test(behind.Hp<behind.MaxHp && (t.Victim.Hp<3000)==(n>=4),"a full lance pierces from four "+n);
        }
        // Stone in the way becomes splinters. A tap cannot break a wall.
        foreach(bool full in new[]{false,true})
        {
            var t=Mage(Studies((Art.Ember,3),(Art.Rock,3)),5);t.Hero.Gauge=500;
            t.Press(Slot.E,new(2.2f,0));t.Wait(40);
            Test(Lying(t,FieldKind.Boulder)!=null && t.Victim.Hp==3000,"a boulder stands");
            if(full)Charge(t,Slot.Q,60,t.Victim.At);else t.Press(Slot.Q);
            int most=0;for(int i=0;i<30;i++){t.Wait(1);most=Math.Max(most,t.Sim.Shots.Count(s=>s.Kind==ShotKind.Magma));}
            Test(most==(full?7:3) && Lying(t,FieldKind.Boulder)==null && t.Victim.Hp<3000,$"splinters {most}");
        }
    }
    static void Waters()
    {
        for(int n=1;n<=10;n++)
        {
            // A tap: no harm, but wet and slow.
            var t=Mage(Studies((Art.Flood,n)),4);t.Hero.Gauge=500;
            t.Press(Slot.W);t.Wait(20);
            Test(t.Victim.Hp==3000 && t.Victim.Wet>t.Sim.Now && t.Victim.Slow>t.Sim.Now && t.Victim.Stunned<=t.Sim.Now && Standing(t,Element.Water)!=null,"a pool only wets and slows "+n);
            // Held: the water first, the jet four tenths of a second after the key.
            t=Mage(Studies((Art.Flood,n)),4);t.Hero.Gauge=500;
            for(int i=0;i<Battle.TapTime+3;i++){t.Hero.Input=new(default,t.Victim.At,Held:Slot.W,Number:i+1);t.Sim.Advance();}
            Test(Standing(t,Element.Water)!=null && t.Hero.Well>0 && t.Victim.Hp==3000,"the water is there while she holds");
            float sp=t.Hero.Gauge;
            Charge(t,Slot.W,50,t.Victim.At);
            Test(t.Hero.Gauge>=sp && t.Hero.Well==0,"paid only once");
            t.Wait(5+Battle.JetDelay-2);Test(t.Victim.Hp==3000 && t.Victim.Stunned<=t.Sim.Now,"the jet warns");
            t.Wait(5);Test(t.Victim.Hp<3000 && t.Victim.Stunned>t.Sim.Now+15,"and throws up "+n);
            Test(t.Hero.Timers[(int)Slot.W]>t.Sim.Now+150,"then the key rests");
            Test(t.Victim.Chill==(n>=10?2:0),"cold all around at ten");
            // From seven on it comes out of the other pool as well.
            t=Mage(Studies((Art.Flood,n)),4);t.Hero.Gauge=500;
            var other=t.Sim.Make(t.Hero,FieldKind.Essence,new(0,4),new(0,4),1.5f,900);other.Sort=(byte)Element.Water;
            var far=t.Sim.Spawn(Kind.Trainer,2,new(0,4));far.NextThink=int.MaxValue;
            Charge(t,Slot.W,40,t.Victim.At);t.Wait(34);
            Test((far.Hp<far.MaxHp)==(n>=7),"jets from every pool "+n);
        }
        // Dropping the key costs what the pool costs.
        var feint=Mage(Studies((Art.Flood,2)),4);
        for(int i=0;i<20;i++){feint.Hero.Input=new(default,feint.Victim.At,Held:Slot.W,Number:i+1);feint.Sim.Advance();}
        feint.Wait(3);
        Test(feint.Hero.Well==0 && feint.Hero.Timers[(int)Slot.W]>feint.Sim.Now+100 && feint.Hero.Gauge<feint.Hero.Traits.Sp-10,"no free pools");
        // Wind on somebody soaked is ice. Wet for a moment is not enough.
        foreach(int wait in new[]{4,40})
        {
            var t=Mage(Studies((Art.Flood,3)),3);t.Hero.Gauge=500;
            t.Press(Slot.W);t.Wait(wait+2);t.Press(Slot.Dodge);t.Wait(2);
            Test((t.Victim.Frozen>t.Sim.Now)==(wait==40) && Lying(t,FieldKind.Ice)!=null && Standing(t,Element.Water)==null,"the gust freezes after "+wait);
            if(wait!=40)continue;
            var beside=t.Sim.Spawn(Kind.Trainer,2,t.Victim.At+new V(0,1.4f));beside.NextThink=int.MaxValue;
            int hp=t.Victim.Hp;t.Sim.Hit(t.Hero,t.Victim,100);
            Test(hp-t.Victim.Hp>=100 && t.Victim.Frozen==0 && t.Victim.Stunned<=t.Sim.Now+6,"a hard hit breaks the ice");
        }
        foreach(int n in new[]{9,10})
        {
            var t=Mage(Studies((Art.Tide,n)),3);t.Victim.Frozen=t.Victim.Stunned=99;
            var beside=t.Sim.Spawn(Kind.Trainer,2,new(3,1.4f));beside.NextThink=int.MaxValue;
            t.Sim.Hit(t.Hero,t.Victim,100);t.Wait(4);Test((beside.Hp<beside.MaxHp)==(n==10),"shards at ten "+n);
        }
        // Ice: enemies slide on, she does not.
        var s=Mage(Studies((Art.Flood,4)));s.Sim.Make(s.Hero,FieldKind.Ice,new(5,0),new(5,0),4,900);
        var foe=s.Sim.Spawn(Kind.Kael,2,new(4,-2));
        void Move(Unit u,V dir,int ticks){for(int i=0;i<ticks;i++){u.Input=new(dir,u.At+V.UnitX);s.Sim.Advance();}}
        Move(foe,V.UnitX,30);float at=foe.At.X;Move(foe,default,20);
        Test(foe.At.X>at+.2f,$"enemies slide {at} {foe.At} {foe.Drift}");
        s.Hero.At=new(4,1);Move(s.Hero,V.UnitX,20);at=s.Hero.At.X;Move(s.Hero,default,20);
        Test(Math.Abs(s.Hero.At.X-at)<.01f,"she keeps her footing");
        // Fire on water hides her.
        var m=Mage(Studies((Art.Flood,3),(Art.Ember,3)),5);m.Hero.Gauge=500;m.Press(Slot.W);m.Wait(40);
        Charge(m,Slot.Q,60,m.Victim.At);m.Wait(24);
        Test(Lying(m,FieldKind.Mist) is {} mist && Standing(m,Element.Water)==null && !m.Sim.Sight(m.Victim,Within(m,mist)),"steam hides her");
        // Water of the land wets and freezes as well.
        var pond=Mage(Studies((Art.Flood,1)),3);((Ring)pond.Sim.Ground).Ponds=[new(new(3,0),new(3,0),1.5f)];
        pond.Press(Slot.Dodge);pond.Wait(2);
        Test(pond.Victim.Frozen>pond.Sim.Now && Lying(pond,FieldKind.Ice)!=null,"the pond of the yard freezes");
    }
    // The river of the real map: impassable, frozen it is a bridge, thawed it
    // puts everybody back on a bank.
    static void Rivers()
    {
        var land=new Province();int crossed=0;
        for(float x=-120;x<120 && crossed<5;x+=1.5f)
            for(float y=-60;y<60 && crossed<5;y+=1.5f)
            {
                V shore=new(x,y),bed=shore+new V(2.2f,0);
                if(!land.CanStand(shore) || !land.Deep(bed))continue;
                var sim=new Battle(land);var u=sim.Spawn(Kind.Thessa,1,shore,Studies((Art.Flood,1)));u.Gauge=500;
                void Go(int n,Order cmd){for(int i=0;i<n;i++){u.Input=cmd;sim.Advance();}}
                Go(60,new(V.UnitX,bed));
                if(land.Deep(u.At))Test(false,"water stops feet "+u.At);
                u.At=shore;
                Go(1,new(default,bed,Slot.Dodge));Go(24,new(default,bed));u.At=shore;
                if(!sim.Frosted(bed))continue;
                bool stood=false;
                for(int i=0;i<40;i++){Go(1,new(V.UnitX,bed));stood|=land.Deep(u.At) && sim.Frosted(u.At);if(stood)break;}
                Test(stood,$"the ice carries at {shore}");
                foreach(var f in sim.Fields)f.End=sim.Now;
                Go(3,default);
                Test(!land.Deep(u.At) && u.Wet>sim.Now,$"back on the bank {u.At}");
                var on=u.At;Go(30,new(-V.UnitX,on));Go(30,new(V.UnitY,on));
                Test(V.Distance(on,u.At)>.3f,"and not stuck");
                crossed++;
            }
        Test(crossed==5,$"rivers were found {crossed}");
    }
    static Unit Within(Trial t,Field f){t.Hero.At=f.A;t.Victim.At=f.A+new V(4,0);t.Victim.Blind=0;return t.Hero;}
    static void Stones()
    {
        for(int n=1;n<=10;n++)
        {
            var t=Mage(Studies((Art.Rock,n)),3);t.Hero.Gauge=900;
            t.Press(Slot.E);t.Wait(24);Test(t.Victim.Hp==3000 && t.Victim.Stunned<=t.Sim.Now,"the dust warns for four tenths of a second");
            t.Wait(8);Test(t.Victim.Hp<3000 && t.Victim.Stunned>t.Sim.Now && Lying(t,FieldKind.Boulder)!=null,"thrown up "+n);
            for(int i=0;i<3;i++){t.Hero.Timers[(int)Slot.E]=0;t.Press(Slot.E,new(0,2+2*i));t.Wait(40);}
            Test(t.Sim.Fields.Count(f=>f.Kind==FieldKind.Boulder && f.Active(t.Sim.Now))==Battle.StoneLimit(n),"number of boulders "+n);
        }
        for(int n=1;n<=10;n+=3)
        {
            // Held: a ring. It takes one shot per stone and arms the fire.
            var t=Mage(Studies((Art.Rock,n),(Art.Ember,4)),6);t.Hero.Gauge=900;
            Charge(t,Slot.E,60,t.Victim.At);t.Wait(6);
            Test(t.Hero.Stones==Battle.GirdLimit(n) && Lying(t,FieldKind.Boulder)==null,"a full ring "+t.Hero.Stones);
            t.Press(Slot.Q);t.Wait(8);Test(t.Hero.Stones==Battle.GirdLimit(n)-1 && t.Sim.Shots.Any(s=>s.Kind==ShotKind.Ember && s.Bounces==1),"a fireball takes one");
            int hp=t.Victim.Hp;t.Wait(40);int with=hp-t.Victim.Hp;
            t.Hero.Stones=0;t.Hero.Timers[(int)Slot.Q]=0;t.Victim.Injured=0;hp=t.Victim.Hp;t.Press(Slot.Q,t.Victim.At);t.Wait(50);
            Test(with>(hp-t.Victim.Hp)*1.15f,$"and strikes harder {with} {hp-t.Victim.Hp}");
            t.Hero.Stones=(byte)Battle.GirdLimit(n);t.Hero.StonesEnd=t.Sim.Now+500;t.Hero.Timers[(int)Slot.Q]=0;Charge(t,Slot.Q,60,t.Victim.At);t.Wait(8);Test(t.Hero.Stones==0,"a full lance takes all");
            // Broken, it throws everybody back. In water it holds on instead.
            foreach(bool mud in new[]{false,true})
            {
                t=Mage(Studies((Art.Rock,n)),1.8f);t.Hero.Stones=4;t.Hero.StonesEnd=900;t.Hero.Timers[(int)Slot.E]=900;
                if(mud)t.Sim.Make(t.Hero,FieldKind.Essence,default,default,1.6f,300).Sort=(byte)Element.Water;
                t.Press(Slot.E);Test(t.Hero.LastAttempt.Result==Outcome.Started,"breaking needs no rest");
                t.Wait(7);Test(t.Hero.Stones==0 && t.Victim.At.X>3.5f!=mud && (t.Victim.Chill==3)==mud,$"broken ring {mud} {t.Victim.At.X} {t.Victim.Chill}");
            }
        }
        {
            var sim=new Battle();var u=sim.Spawn(Kind.Thessa,1,default,Studies((Art.Rock,3)));var archer=sim.Spawn(Kind.Iven,2,new(7,0));
            u.Stones=4;u.StonesEnd=900;archer.Input=new(default,u.At,Slot.Q);
            for(int i=0;i<60;i++)sim.Advance();
            Test(u.Stones<4 && u.MaxHp-u.Hp<40,$"the ring takes the shot {u.Stones} {u.MaxHp-u.Hp}");
            for(int i=0;i<900;i++)sim.Advance();
            Test(u.Stones==0,"and does not last");
        }
        var w=Mage(Studies((Art.Rock,3)),7);w.Press(Slot.E,new(3,0));w.Wait(40);
        Test(w.Sim.Walk(w.Victim,new(4.6f,0),new(3.9f,0)).X>4 && w.Sim.Walk(w.Hero,new(4.6f,0),new(3.9f,0)).X<4,"only enemies are stopped");
    }
    static void Gusts()
    {
        var t=Mage(Studies((Art.Rock,3)),2.4f);
        t.Press(Slot.Dodge);t.Wait(12);
        Test(t.Hero.At.X<-2.5f && t.Victim.At.X>4 && t.Victim.Stunned<=t.Sim.Now,$"she flies back, they fly away {t.Hero.At.X} {t.Victim.At.X}");
        // A wall behind somebody makes it a stun.
        t=Mage(Studies((Art.Rock,3)),2.4f);((Ring)t.Sim.Ground).Ruins=[new(new(4,0),new(.4f,3))];
        t.Press(Slot.Dodge);t.Wait(2);Test(t.Victim.Stunned>t.Sim.Now+20,$"against a wall {t.Victim.At} {t.Victim.Stunned-t.Sim.Now}");
        // The wind carries the boulder, the boulder carries the enemy.
        foreach(bool wall in new[]{false,true})
        {
            t=Mage(Studies((Art.Rock,3)),5.2f);if(wall)((Ring)t.Sim.Ground).Ruins=[new(new(7,0),new(.4f,3))];
            t.Press(Slot.E,new(2,0));t.Wait(40);
            bool pinned=false;t.Press(Slot.Dodge);
            for(int i=0;i<32;i++){t.Wait(1);pinned|=t.Sim.Events.Any(e=>e.Spark==Spark.Pinned);}
            Test(t.Victim.Hp<3000 && t.Victim.At.X>(wall?5.5f:7) && pinned==wall,$"boulder on the wind {t.Victim.At.X} {pinned}");
        }
    }
    static void ElementSheet()
    {
        var novice=Sheet.Novice(Kind.Thessa);var veteran=Sheet.Veteran(Kind.Thessa);
        Test(Sheet.Valid(novice,1,1) && Sheet.Valid(veteran) && Sheet.Spent(veteran)==Sheet.ArtPoints(50),$"starting sheets {Sheet.Spent(veteran)} {Sheet.StatsSpent(veteran)}");
        Test(Sheet.Normal(Kind.Thessa,Sheet.Veteran(Kind.Nyra))==veteran && Sheet.Normal(Kind.Nyra,veteran)==Sheet.Veteran(Kind.Nyra),"a sheet belongs to one class");
        Test(new Battle().Spawn(Kind.Thessa,1,default,Sheet.Veteran(Kind.Nyra)).Build==veteran,"foreign sheet is replaced");
        for(int xp=0;xp<=Sheet.XpCap;xp+=160)
        {
            var kit=Sheet.Suggest(novice,xp);
            Test(Sheet.Valid(kit,Sheet.Base(xp),Sheet.Job(xp)) && Sheet.Belongs(kit,Kind.Thessa),"suggested sheet is affordable");
        }
        var weak=Mage(novice).Hero.Traits;
        foreach(Stat stat in Enum.GetValues<Stat>())Test(Mage(novice.With(stat,60)).Hero.Traits!=weak,"attribute does something "+stat);
        foreach(var spec in ElementBook.Arts)Test(spec.Stages.Length>=2 && spec.Stages[^1].Rank==10,"stages of "+spec.Name);
    }
    static void Walls()
    {
        for(int n=1;n<=10;n++)
        {
            var t=Mage(Key(Studies((Art.Bulwark,n)),Art.Bulwark),7);
            Charge(t,Slot.D,60,new(3,0));t.Wait(10);
            var wall=Standing(t,Element.Earth);
            Test(wall!=null && Math.Abs(V.Distance(wall.A,wall.B)-2*Battle.WallHalf(n))<.02f && Math.Abs(wall.A.X-3)<.02f && Math.Abs(wall.B.X-3)<.02f,"across the pointer "+n);
            Test(t.Sim.Fields.Count(f=>f.Kind==FieldKind.Essence && f.Flipped)==(n>=7?2:0),"ends close from seven");
            Test(t.Sim.Walk(t.Victim,new(4,0),new(2,0)).X>2.9f && t.Sim.Walk(t.Hero,new(4,0),new(2,0)).X<2.1f,"only enemies are stopped");
            var tap=Mage(Key(Studies((Art.Bulwark,n)),Art.Bulwark),7);tap.Hero.Input=new(default,new(3,0),Slot.D,Number:1,Turned:true);tap.Sim.Advance();tap.Wait(10);
            var small=Standing(tap,Element.Earth);
            Test(small!=null && V.Distance(small.A,small.B)<2*Battle.WallHalf(n)*.7f && Math.Abs(small.A.Y)<.02f,"a tap is short, Shift turns it lengthwise");
            var on=Mage(Key(Studies((Art.Bulwark,n)),Art.Bulwark),3);Charge(on,Slot.D,60,new(3,0));on.Wait(10);
            Test(on.Victim.Hp==3000 && on.Victim.Stunned<=on.Sim.Now && V.Distance(on.Victim.At,new(3,0))>.3f && (on.Victim.Chill>0)==(n>=4),"it shoves whoever stands there and does no harm "+n);
            t.Wait(330);Test(Standing(t,Element.Earth)==null,"it falls");
        }
        var duel=new Battle();
        var u=duel.Spawn(Kind.Thessa,1,default,Studies((Art.Rock,3)));var archer=duel.Spawn(Kind.Iven,2,new(7,0));
        u.Input=new(default,new(3,0),Slot.E);
        for(int i=0;i<40;i++)duel.Advance();
        archer.Input=new(default,u.At,Slot.Q);
        for(int i=0;i<60;i++)duel.Advance();
        Test(u.Hp==u.MaxHp && duel.Fields.First(f=>f.Kind==FieldKind.Boulder).Health<Battle.WallHealth(u,Art.Rock)*.8f-1,"a boulder takes the shot");
    }
    // Loads orbs in this order without going through the basic attack.
    static void Give(Trial t,params Element[] row)
    {
        t.Hero.OrbCount=(byte)row.Length;t.Hero.OrbRow=0;
        for(int i=0;i<row.Length;i++)t.Hero.OrbRow|=(ushort)((int)row[i]<<2*i);
    }
    static int Count(Trial t,Spark spark,int ticks)
    {
        int seen=0;
        for(int i=0;i<ticks;i++){t.Wait(1);seen+=t.Sim.Events.Count(e=>e.Spark==spark);}
        return seen;
    }
    static void Orbs()
    {
        Loadout Kit(int n)=>Studies((Art.Orbs,n)).Put(Slot.D,Art.Orbs);
        // Basic attacks load them in the element of the last spell, five at most.
        var t=Mage(Kit(1));
        void Swing()
        {
            for(int i=0;i<60;i++){t.Hero.Input=new(default,t.Victim.At,Slot.Basic,Selected:t.Victim.Id,Number:t.Sim.Now+1);t.Sim.Advance();}
        }
        t.Press(Slot.W,new(5,0));t.Wait(60);Swing();
        int wet=t.Hero.OrbCount;
        Test(wet>0 && Battle.OrbAt(t.Hero,0)==Element.Water,"water orbs after the pool");
        t.Press(Slot.E,new(3,4));t.Wait(40);
        Test(t.Hero.Attuned==Element.Earth && Battle.OrbAt(t.Hero,0)==Element.Water,"old orbs keep their element");
        for(int i=0;i<8;i++)Swing();
        Test(t.Hero.OrbCount==5 && Battle.OrbAt(t.Hero,4)==Element.Earth,"five at most");
        var bare=Mage(Key(Studies((Art.Gale,1)),Art.Gale));
        for(int i=0;i<90;i++){bare.Hero.Input=new(default,bare.Victim.At,Slot.Basic,Selected:bare.Victim.Id,Number:bare.Sim.Now+1);bare.Sim.Advance();}
        Test(bare.Hero.OrbCount==0,"no orbs without the art");

        // A tap sends the oldest, holding sends all of them one after another.
        t=Mage(Kit(1));Give(t,Element.Water,Element.Fire,Element.Air);
        t.Press(Slot.D);t.Wait(30);
        Test(t.Hero.OrbCount==2 && t.Victim.Wet>t.Sim.Now && Battle.OrbAt(t.Hero,0)==Element.Fire,"one for a tap");
        t=Mage(Kit(1));Give(t,Element.Fire,Element.Fire,Element.Fire,Element.Fire,Element.Fire);
        float start=t.Victim.At.X;
        Charge(t,Slot.D,14,new(5,0));
        Test(Count(t,Spark.Orbhit,60)==5 && t.Hero.OrbCount==0,"all of them for a hold");
        float pushed=t.Victim.At.X-start;
        Test(pushed is >.4f and <1.05f && t.Victim.Stunned<=t.Sim.Now,"the push fades within a volley "+pushed);

        // What each element does
        t=Mage(Kit(1));Give(t,Element.Earth);t.Victim.Stunned=0;t.Press(Slot.D);
        for(int i=0;i<30 && t.Victim.Hp==t.Victim.MaxHp;i++)t.Wait(1);
        Test(t.Victim.Hp<t.Victim.MaxHp && t.Victim.Stunned>t.Sim.Now+8,"stone interrupts");
        t=Mage(Kit(1));Give(t,Element.Air);t.Press(Slot.D);t.Wait(30);
        Test(t.Victim.At.X>6.7f,"wind pushes far");
        t=Mage(Kit(1));Give(t,Element.Fire);t.Victim.Frozen=t.Victim.Stunned=t.Sim.Now+60;t.Press(Slot.D);
        Test(Seen(t,Spark.Thaw,30),"fire breaks the ice");
        foreach(var (e,spark) in new[]{(Element.Fire,Spark.Shiver),(Element.Air,Spark.Roll)})
        {
            t=Mage(Kit(1),6);t.Press(Slot.E,new(3,0));t.Wait(50);Give(t,e);t.Press(Slot.D,new(6,0));
            Test(Seen(t,spark,30),"an orb meets the boulder "+e);
        }

        // Water conducts. From seven on they need no water.
        foreach(int n in new[]{1,7})foreach(bool soaked in new[]{false,true})
        {
            t=Mage(Kit(n));var b=t.Sim.Spawn(Kind.Trainer,2,new(7,2));b.NextThink=int.MaxValue;
            if(soaked)t.Victim.Wet=b.Wet=999;
            Give(t,Element.Fire);t.Press(Slot.D);t.Wait(45);
            Test((b.Hp<b.MaxHp)==(soaked || n==7),$"leap {n} {soaked}");
        }
        foreach(int n in new[]{3,4})
        {
            t=Mage(Kit(n));Charge(t,Slot.Q,Battle.FullAt(t.Hero)+2,new(5,0));
            Test(t.Hero.OrbCount==(n>=4?1:0),"a perfect spell loads "+n);
        }
        foreach(int n in new[]{9,10})
        {
            t=Mage(Kit(n));Give(t,Element.Earth,Element.Fire,Element.Water,Element.Air,Element.Fire);
            Charge(t,Slot.D,14,new(5,0));t.Wait(60);
            Test(t.Hero.OrbCount==(n==10?1:0) && (n==9 || Battle.OrbAt(t.Hero,0)==Element.Earth),"the first returns "+n);
        }

        // Fire burns on. Two gusts on somebody soaked are ice, one is not.
        t=Mage(Kit(1));Give(t,Element.Fire);t.Press(Slot.D);t.Wait(40);int left=t.Victim.Hp;t.Wait(60);
        Test(t.Victim.Hp<left,"fire orbs burn");
        foreach(int n in new[]{1,2})
        {
            t=Mage(Kit(1),4);t.Victim.Wet=9999;Give(t,Enumerable.Repeat(Element.Air,n).ToArray());Charge(t,Slot.D,14,t.Victim.At);
            Test(Seen(t,Spark.Freeze,40)==(n==2),"cold first, then ice "+n);
        }
        // Whoever comes close takes the front one, not all of them at once.
        foreach(var e in Enum.GetValues<Element>())
        {
            t=Mage(Kit(1),1.4f);Give(t,e,Element.Fire,Element.Fire);var at=t.Victim.At;t.Wait(3);
            Test(t.Hero.OrbCount==2 && t.Victim.Hp<t.Victim.MaxHp && t.Victim.MaxHp-t.Victim.Hp<30 && t.Victim.Stunned<=t.Sim.Now+Battle.ShoveStagger,"the guard bites once "+e);
            Test(e switch {Element.Water=>t.Victim.Wet>t.Sim.Now,Element.Fire=>t.Victim.Injured>t.Sim.Now,Element.Earth=>t.Victim.At.X>at.X+1,_=>Math.Abs(t.Victim.At.Y)>1},"touch of "+e);
        }
        t=Mage(Kit(1),1.4f);Give(t,Element.Water,Element.Water);t.Victim.Invisible=900;t.Wait(2);Test(t.Victim.Revealed>t.Sim.Now,"it finds the unseen");
        // Clicked on herself she drinks them.
        t=Mage(Kit(1));t.Hero.Hp=300;Give(t,Element.Water,Element.Earth,Element.Fire,Element.Air);t.Press(Slot.D,t.Hero.At,-1);t.Wait(8);
        Test(t.Hero.OrbCount==3 && t.Hero.Hp>315 && t.Hero.Hp<345,"water heals a little "+t.Hero.Hp);
        t.Hero.Timers[(int)Slot.D]=0;int slow=Battle.FullAt(t.Hero);Charge(t,Slot.D,14,t.Hero.At);t.Wait(8);
        Test(t.Hero.OrbCount==0 && t.Hero.Shield>0 && t.Hero.Quick>t.Sim.Now && Battle.FullAt(t.Hero)<slow*.7f,"stone, fire and wind");
        Charge(t,Slot.Q,14,t.Victim.At);Test(!t.Hero.Eager,"the flame is used once");

        // Clicked too early: it waits for the leap, costs nothing until then,
        // and is forgotten with the next spell, on Stop or after its time.
        Trial Early(int first=0)
        {
            var w=Mage(Studies((Art.Orbs,1),(Art.Gale,3)).Put(Slot.D,Art.Orbs).Put(Slot.F,Art.Gale),11);
            Give(w,Element.Fire,Element.Fire);w.Press(Slot.D,new(11,0));
            return w;
        }
        t=Early();
        Test(t.Hero.LastAttempt.Result==Outcome.Buffered && t.Hero.WishTarget==t.Victim.Id && t.Hero.OrbCount==2 && t.Hero.Gauge>=t.Hero.Traits.Sp-1,"the click is kept for free");
        t.Press(Slot.F,new(5,0));
        Test(Seen(t,Spark.Orbhit,40) && t.Hero.OrbCount==1,"it goes off on arrival");
        t=Early();t.Press(Slot.Q,new(0,5));t.Press(Slot.F,new(5,0));
        Test(!Seen(t,Spark.Orbhit,60),"another spell forgets it");
        t=Early();t.Hero.Input=new(default,default,Edge:InputEdge.Stop,Number:t.Sim.Now+1);t.Sim.Advance();
        Test(t.Hero.WishEnd==0,"Stop forgets it");
        t=Early();t.Wait(Battle.WishTime+2);Test(t.Hero.WishEnd==0 && t.Hero.OrbCount==2,"it runs out");
        t=Mage(Kit(1));t.Press(Slot.D);Test(t.Hero.LastAttempt.Result==Outcome.NeedRunes,"nothing to send");
        t=Mage(Kit(1),20);Give(t,Element.Fire);t.Press(Slot.D);
        Test(t.Hero.LastAttempt.Result==Outcome.NoTarget && t.Hero.OrbCount==1,"too far to remember");
    }
    static void Gales()
    {
        for(int n=1;n<=10;n++)
        {
            var t=Mage(Key(Studies((Art.Gale,n)),Art.Gale),3.2f);
            t.Press(Slot.D,new(0,4));t.Wait(9);
            Test(t.Hero.At.Y>3.9f && Standing(t,Element.Air)!=null,"leap and whirl "+n);
            t.Press(Slot.D,new(0,0));
            Test((t.Hero.LastAttempt.Result==Outcome.Started)==(n>=7),"second leap from seven");
        }
        var held=Mage(Key(Studies((Art.Gale,3)),Art.Gale));held.Hero.Rooted=100;held.Press(Slot.D,new(0,4));
        Test(held.Hero.LastAttempt.Result==Outcome.Locked,"roots hold a leap");
    }
    static void Flames()
    {
        foreach(int n in new[]{1,4,7,10})
        {
            var t=Mage(Key(Studies((Art.Blaze,n)),Art.Blaze),3);Charge(t,Slot.D,60,new(3,0));t.Wait(10);
            var fire=Lying(t,FieldKind.Blaze)!;
            Test(fire!=null && Math.Abs(fire.A.X-3)<.02f && V.Distance(fire.A,fire.B)>2*Battle.BlazeHalf(n)-.05f,"flames across the pointer");
            int last=t.Victim.Hp,worst=0;
            for(int i=0;i<60;i++){t.Wait(1);worst=Math.Max(worst,last-t.Victim.Hp);last=t.Victim.Hp;}
            Test(t.Victim.Hp<3000 && worst<30 && t.Victim.Stunned<=t.Sim.Now,"small bites, no blow "+worst);
            Test((t.Victim.Slow>t.Sim.Now)==(n>=10),"burning slows at ten");
            t.Victim.At=new(8,0);int hp=t.Victim.Hp;t.Wait(60);Test(t.Victim.Hp<hp,"it burns on outside");
            t.Wait(80);hp=t.Victim.Hp;t.Wait(40);Test(t.Victim.Hp==hp,"and goes out");
            t=Mage(Key(Studies((Art.Blaze,n)),Art.Blaze),7);t.Press(Slot.D,new(3,0));t.Wait(12);
            t.Press(Slot.Q);t.Wait(6);
            Test(t.Sim.Shots.Any(s=>s.Kind==ShotKind.Ember) && Seen(t,Spark.Kindle,8)==(n>=7),"fireballs grow in it from seven");
        }
        // Creatures cannot simply walk through.
        var sim=new Battle();var u=sim.Spawn(Kind.Thessa,1,default,Key(Studies((Art.Blaze,4)),Art.Blaze));u.Hp=u.MaxHp=9000;
        var beast=sim.Spawn(Kind.Moss,2,new(3.5f,0));beast.Hp=beast.MaxHp=9000;
        u.Input=new(default,new(3,0),Slot.D);sim.Advance();u.Input=default;
        for(int i=0;i<40;i++){beast.NextThink=int.MaxValue;sim.Advance();}
        Test(beast.At.X>4 && beast.Hp<9000,"a beast recoils from fire "+beast.At);
    }
    static void Bolts()
    {
        Loadout Kit(int n,params (Art,int)[] more)=>Key(Studies([(Art.Bolt,n),..more]),Art.Bolt);
        Unit Extra(Trial t,V at,bool wet=true){var v=t.Sim.Spawn(Kind.Trainer,2,at);v.NextThink=int.MaxValue;if(wet)v.Wet=9999;return v;}
        void Point(Trial t,V aim,int ticks){for(int i=0;i<ticks;i++){t.Hero.Input=new(default,aim,Number:t.Sim.Now+1);t.Sim.Advance();}}
        foreach(int n in new[]{1,4,7,10})
        {
            // It runs from one wet body to the next and stuns none of them.
            var t=Mage(Kit(n));t.Victim.Wet=9999;var b=Extra(t,new(7,2));var dry=Extra(t,new(5,-3),false);
            t.Press(Slot.D);t.Wait(60);
            Test(t.Victim.Hp<3000 && b.Hp<b.MaxHp && dry.Hp==dry.MaxHp && t.Victim.Stunned<=t.Sim.Now && b.Stunned<=t.Sim.Now,"it passes through the wet only "+n);
            // The second press strikes where it is.
            t=Mage(Kit(n));t.Victim.Wet=9999;b=Extra(t,new(8.5f,2));
            t.Press(Slot.D);t.Wait(18);int hp=t.Victim.Hp,far=b.Hp;t.Press(Slot.D);
            Test(t.Hero.LastAttempt.Result==Outcome.Started && hp-t.Victim.Hp>40 && t.Victim.Stunned>t.Sim.Now+10 && !t.Sim.Soaked(t.Victim) && b.Hp==far,"discharge on the first "+n);
            Test((t.Sim.Owned(t.Hero,FieldKind.Current)!=null)==(n==10),"a second charge at ten");
            // Too late, and nobody stands there any more.
            t=Mage(Kit(n));t.Press(Slot.D);t.Wait(18);t.Victim.At=new(5,4);var stone=t.Sim.Owned(t.Hero,FieldKind.Current);
            if(stone!=null){stone.Target=-1;stone.Host=-5;}
            t.Wait(3);Test(t.Sim.Owned(t.Hero,FieldKind.Current)==null,"it needs something to rest on");
        }
        // The pointer decides which way it takes.
        foreach(int side in new[]{-1,1})
        {
            var t=Mage(Kit(1));t.Victim.Wet=9999;var up=Extra(t,new(7,3));var down=Extra(t,new(7,-3));
            t.Press(Slot.D);Point(t,new(7,3*side),44);
            Test((up.Hp<up.MaxHp)==(side>0) && (down.Hp<down.MaxHp)==(side<0),"the pointer leads it "+side);
        }
        // Boulders are masts: around the corner. A pool warns before it strikes.
        {
            var t=Mage(Kit(1,(Art.Rock,2)));t.Victim.At=new(5,4.4f);
            var rock=t.Sim.Make(t.Hero,FieldKind.Boulder,new(5,3.2f),new(5,3.2f),Battle.StoneRadius,900);rock.Health=200;
            t.Press(Slot.D,rock.A,-1);t.Wait(18);int hp=t.Victim.Hp;t.Press(Slot.D);
            Test(t.Victim.Hp<hp && t.Victim.Stunned<=t.Sim.Now,"a boulder strikes around itself");
            t=Mage(Kit(1,(Art.Flood,2)));t.Sim.Make(t.Hero,FieldKind.Essence,new(5,0),new(5,0),1.5f,900).Sort=(byte)Element.Water;
            t.Press(Slot.D,new(5,.9f),-1);t.Hero.Action=default;t.Wait(1);
            foreach(var f in t.Sim.Fields.Where(f=>f.Kind==FieldKind.Current).ToArray())f.End=t.Sim.Now;
            t=Mage(Kit(1,(Art.Flood,2)));t.Victim.At=new(5,6);t.Sim.Make(t.Hero,FieldKind.Essence,new(5,0),new(5,0),1.5f,900).Sort=(byte)Element.Water;
            t.Press(Slot.D,new(5,0),-1);t.Wait(18);t.Press(Slot.D);t.Victim.At=new(5,0);t.Wait(Battle.ShockDelay-3);
            Test(t.Victim.Hp==t.Victim.MaxHp && t.Victim.Stunned<=t.Sim.Now,"a pool crackles first");
            t.Wait(5);Test(t.Victim.Hp<t.Victim.MaxHp && t.Victim.Stunned>t.Sim.Now+10 && Standing(t,Element.Water)==null,"then it strikes and is gone");
            // Around herself, when stones circle her.
            t=Mage(Kit(1,(Art.Rock,2)),2);t.Hero.Stones=3;t.Hero.StonesEnd=900;t.Victim.At=new(0,2.2f);
            t.Press(Slot.D,default,-1);t.Wait(18);Test(t.Victim.Hp<t.Victim.MaxHp,"once around the ring");
            hp=t.Victim.Hp;t.Press(Slot.D);Test(hp-t.Victim.Hp>40,"and out of it");
        }
        foreach(int n in new[]{6,7})
        {
            var t=Mage(Kit(n,(Art.Orbs,1)));t.Victim.Wet=9999;Extra(t,new(5,1));t.Press(Slot.D);t.Wait(18);t.Press(Slot.D);
            Test(t.Hero.OrbCount==(n>=7?1:0),"an air orb from seven "+t.Hero.OrbCount);
        }
        var none=Mage(Kit(1),20);none.Press(Slot.D);
        Test(none.Hero.LastAttempt.Result==Outcome.NoTarget,"needs a target");
    }
    static void Vortices()
    {
        foreach(int n in new[]{1,7,10})
        {
            var t=Mage(Key(Studies((Art.Vortex,n),(Art.Blaze,1)),Art.Vortex));t.Victim.At=new(5,2.2f);t.Hero.Gauge=500;
            var stone=t.Sim.Make(t.Hero,FieldKind.Boulder,new(5,-2.2f),new(5,-2.2f),.75f,400);stone.Health=100;
            var fire=t.Sim.Make(t.Hero,FieldKind.Blaze,new(6.6f,-.5f),new(6.6f,.5f),.5f,400);
            t.Press(Slot.D,new(5,0));t.Wait(24);
            int hp=t.Victim.Hp;bool up=false;
            for(int i=0;i<Battle.VortexTime(n);i++){t.Wait(1);up|=t.Victim.Stunned>t.Sim.Now+8;}
            Test(V.Distance(t.Victim.At,new(5,0))<1.4f && V.Distance(stone.A,new(5,0))<1.6f,$"gathers {t.Victim.At} {stone.A}");
            Test((fire.A.X<6.2f)==(n>=7) && up==(n>=10),"stages of the vortex "+n);
            // Somebody who runs from the start gets out.
            var sim=new Battle();var u=sim.Spawn(Kind.Thessa,1,default,Key(Studies((Art.Vortex,n)),Art.Vortex));
            var foe=sim.Spawn(Kind.Kael,2,new(5,1.2f));
            for(int i=0;i<90;i++){u.Input=i==0?new(default,new(5,0),Slot.D,Number:1):default;foe.Input=new(V.UnitY,new(5,9));sim.Advance();}
            Test(foe.At.Y>Battle.VortexRadius(n),"running helps "+foe.At);
        }
    }
    static void Shells()
    {
        foreach(int n in new[]{1,4,7,10})
        {
            var t=Mage(Key(Studies((Art.Shell,n)),Art.Shell),2);var u=t.Hero;u.Hp=u.MaxHp/2;u.Slow=900;int hp=u.Hp;
            t.Press(Slot.D,u.At,u.Id);t.Wait(10);
            Test(u.Safe>t.Sim.Now && u.Stunned>t.Sim.Now && !t.Sim.Hit(t.Victim,u,90) && Lying(t,FieldKind.Shell)!=null,"nothing reaches her "+n);
            Test((u.Slow<=t.Sim.Now)==(n>=10),"frees at ten");
            t.Wait(Battle.ShellTime(n));
            Test(u.Stunned<=t.Sim.Now && t.Victim.Chill>0 && (t.Victim.Wet>t.Sim.Now)==(n>=7) && (u.Hp>hp+10)==(n>=4),"breaks open "+n);
        }
        var f=Mage(Key(Studies((Art.Shell,1)),Art.Shell),8);var friend=f.Sim.Spawn(Kind.Kael,1,new(0,3));
        f.Press(Slot.D,friend.At,friend.Id);f.Wait(10);
        Test(friend.Safe>f.Sim.Now && f.Hero.Safe<=f.Sim.Now,"for a friend");
    }
    static void Blessings()
    {
        for(int n=1;n<=10;n++)
        {
            var t=Mage(Key(Studies((Art.Spring,n)),Art.Spring));
            var a=t.Sim.Spawn(Kind.Kael,1,new(0,3));var b=t.Sim.Spawn(Kind.Kael,1,new(0,5));
            a.Hp=200;a.Rooted=500;
            t.Press(Slot.D,a.At,a.Id);t.Wait(8);
            Test(a.Shield>0 && (a.Rooted<=t.Sim.Now)==(n>=4) && (b.Shield>0 || t.Hero.Shield>0)==(n>=7) && (a.Hp>200)==(n>=10),"blessing "+n);
            Test(Standing(t,Element.Water)!=null,"a pool below the friend");
        }
        var self=Mage(Key(Studies((Art.Spring,1)),Art.Spring));self.Press(Slot.D,new(5,5));self.Wait(8);
        Test(self.Hero.Shield>0,"without a friend she blesses herself");
    }
    static void Concords()
    {
        Trial Built(int n,params Element[] set)
        {
            var t=Mage(Studies((Art.Concord,n)));var u=t.Hero;V at=new(5,0);
            foreach(var e in set)
            {
                if(e==Element.Earth){t.Sim.Make(u,FieldKind.Boulder,at+V.UnitY,at+V.UnitY,.8f,900).Health=300;continue;}
                bool fire=e==Element.Fire;
                t.Sim.Make(u,fire?FieldKind.Blaze:FieldKind.Essence,at-(fire?V.UnitY:default),at+(fire?V.UnitY:default),fire?.5f:1.5f,900).Sort=(byte)e;
            }
            return t;
        }
        int Harm(Trial t)
        {
            // Burning and pools do their own work before. Only the chord counts.
            t.Press(Slot.R,new(5,0));t.Wait(18+Battle.ConcordTime-2);int hp=t.Victim.Hp=3000;t.Wait(3);
            return hp-t.Victim.Hp;
        }
        for(int n=1;n<=10;n++)
        {
            var t=Mage(Studies((Art.Concord,n)));t.Press(Slot.R,new(5,1));t.Wait(18+Battle.ConcordTime-3);
            Test(t.Victim.Hp==3000,"it keeps its time");
            Test((t.Victim.Slow>t.Sim.Now)==(n>=4) && (V.Distance(t.Victim.At,new(5,0))>.1f)==(n>=7),$"stages of the chord {n}");
            t.Wait(6);Test(t.Victim.Hp<3000 && t.Victim.Stunned<=t.Sim.Now+10,"only a gust "+n);
        }
        int none=Harm(Built(1)),one=Harm(Built(1,Element.Water)),two=Harm(Built(1,Element.Water,Element.Earth)),three=Harm(Built(1,Element.Water,Element.Earth,Element.Fire)),
            four=Harm(Built(1,Element.Water,Element.Earth,Element.Fire,Element.Air)),same=Harm(Built(1,Element.Water,Element.Water,Element.Water));
        Test(none<one && one<two && two<three && three<=four && same==one && four<=none*Battle.ChordCap/Battle.ChordGust+4,$"every element adds, up to a limit {none} {one} {two} {three} {four} {same}");
        foreach(int n in new[]{9,10})
        {
            var t=Built(n,Element.Water,Element.Earth,Element.Fire);Harm(t);
            Test(t.Victim.Stunned>t.Sim.Now+10 && t.Victim.Wet>t.Sim.Now && t.Sim.Choir(t.Hero,new(5,0),4).Count==0,"it lifts and everything is spent");
            t.Victim.Hp=3000;t.Victim.Injured=0;foreach(var f in t.Sim.Fields)if(f.Kind==FieldKind.Scorch)f.End=t.Sim.Now;
            t.Wait(Battle.EchoTime+3);Test((t.Victim.Hp<3000)==(n==10),"it echoes at ten");
        }
        // The opponent clears the ground, she loses the comet.
        var c=Built(1,Element.Water,Element.Earth,Element.Fire);
        Test(Battle.Kinds(c.Sim.Choir(c.Hero,new(5,0),3))==Battle.CometKinds,"three kinds");
        c.Sim.Fields.First(f=>f.Kind==FieldKind.Boulder).End=c.Sim.Now;
        Test(Battle.Kinds(c.Sim.Choir(c.Hero,new(5,0),3))==2,"one less");
        // Placed during the warning it still joins.
        var late=Built(1);late.Press(Slot.R,new(5,0));late.Wait(50);late.Sim.Make(late.Hero,FieldKind.Essence,new(5,0),new(5,0),1.5f,900).Sort=(byte)Element.Water;late.Wait(45);
        Test(late.Victim.Wet>0 && 3000-late.Victim.Hp>none+10,"built while it rings");
        var cut=Mage(Studies((Art.Concord,3)));cut.Press(Slot.R);cut.Wait(6);cut.Sim.Disable(cut.Victim,cut.Hero,20);cut.Wait(120);
        Test(cut.Victim.Hp==3000,"an early stun stops it");
    }
    static void HomingShots()
    {
        var t=Mage(Sheet.Novice(Kind.Thessa),6);
        t.Hero.Input=new(default,t.Victim.At,Attack:true,Selected:t.Victim.Id);t.Sim.Advance();
        for(int i=0;i<50;i++){t.Victim.At+=new V(0,.09f);t.Wait(1);}
        Test(t.Victim.Hp<3000,"a clicked basic attack arrives");
    }
    static void ElementsTravel()
    {
        // The sheet, the charge and the elements survive the disk and the wire.
        string path=Path.Combine(Path.GetTempPath(),"catallaxy-thessa-"+Guid.NewGuid().ToString("N"));
        try
        {
            var store=new Archive(path);
            var world=new Realm(store);
            var p=world.Enter(Identity(),"Thessa",Kind.Thessa);
            Test(p.Data.Build==Sheet.Novice(Kind.Thessa) && p.Data.Versus==Sheet.Veteran(Kind.Thessa),"new traveller");
            p.Body.Holding=Slot.W;p.Body.DrawFrom=7;p.Body.Chill=2;p.Body.ChillEnd=88;p.Body.Wet=77;p.Body.Frozen=66;p.Body.Drift=new(.1f,.2f);p.Body.CritMeter=44;p.Body.Stones=5;p.Body.StonesEnd=91;p.Body.Well=12;p.Body.Eager=true;p.Body.WetFrom=70;
            world.Sim.Fields.Add(new(){Kind=FieldKind.Essence,Sort=2,Critical=true,Owner=p.Body.Id,End=world.Sim.Now+99});
            var shared=Wire.Public(world,[]);
            var copy=Wire.Read([..shared,..Wire.Private(p)]);
            var u=copy.Sim.At(p.Body.Id)!;var f=copy.Sim.Fields[^1];
            Test(u.Holding==Slot.W && u.DrawFrom==7 && u.Chill==2 && u.ChillEnd==88 && u.Wet==77 && u.Frozen==66 && u.Drift==new V(.1f,.2f) && u.CritMeter==44 && u.Stones==5 && u.StonesEnd==91 && u.Well==12 && u.Eager && u.WetFrom==70 && u.Build==p.Body.Build && f.Element==Element.Air && f.Critical,"wire");
        }
        finally{if(Directory.Exists(path))Directory.Delete(path,true);else if(File.Exists(path))File.Delete(path);}
    }
}
