#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Catallaxy.World;
using V=System.Numerics.Vector2;

internal static partial class Checks
{
    static int checks;
    internal static void Test(bool result,string name)
    {
        if(!result)throw new InvalidOperationException(name);
        checks++;
    }

    static void ControlsTest()
    {
        Hero kael=Catalog.Get(Kind.Kael);
        Loadout kit=Loadout.Template(0);
        foreach(Profile profile in Enum.GetValues<Profile>())
        foreach(Layout layout in Enum.GetValues<Layout>())
        {
            var map=new Keymap(profile,layout);
            var pad=new Controls(map);
            Test(map.Keys.Values.Distinct().Count()==map.Keys.Count,"no ambiguous keys");
            string guard=profile==Profile.Mouse?"W":"F";
            var target=new V(2,1);
            foreach(var slot in new[]{Slot.Q,Slot.W,Slot.E,Slot.R,Slot.D,Slot.F,Slot.Dodge})
            {
                if(layout==Layout.Reference && slot is Slot.D or Slot.F)continue;
                var key=map.Keys[(Button)slot];
                pad.Down(key,target,8,kael,kit);
                var cmd=pad.Next(default,-target);
                Test(cmd.Cast==slot && cmd.Aim==target,"preserve press "+slot);
                pad.Down(key,-target,10,kael,kit);
                Test(pad.Next(default,default).Cast==Slot.None,"no repeats");
                pad.Up(key.Code,-target,11);
                Test(pad.Next(default,default).Cast==Slot.None,"release is not another ability");
            }
            pad.Open(Layer.Chat);
            pad.Down(new("Q"),target,3,kael,kit);
            Test(!pad.Next(default,target).HasAction,"no chat cast");
            foreach(var overlay in new[]{Layer.Placement,Layer.Book,Layer.Wheel,Layer.Dialog,Layer.Map})
            {
                pad.Open(overlay);
                pad.Down(new(guard),target,6,kael,kit);
                Test(pad.Next(default,target).Cast==Slot.W && pad.Panel==Layer.Game,"guard over "+overlay);
                pad.Up(guard,target,6);
            }
            foreach(string button in new[]{"Q",guard,"Space","MouseLeft"})
                pad.Down(new(button),target,10,kael,kit);
            Test(pad.Next(default,target).Cast==Slot.Dodge,"dodge priority");
            Test(!pad.Switch(new(),false),"no profile while held");
            pad.Clear();
            pad.Down(new("Q"),target,11,kael,kit);
            Test(!pad.Next(default,target).HasAction,"no hold after focus loss");
            foreach(string button in new[]{"Q",guard,"Space","MouseLeft"})pad.Up(button,target,11);
            Test(!pad.Switch(new(),true),"no hostile switch");
            Test(pad.Switch(map,false),"accept neutral switch");
            pad.Preview=true;
            var q=layout==Layout.Shift?new Binding("Q",true):new Binding("Q");
            pad.Down(q,target,12,kael,kit);
            pad.Up("Shift",target,14);
            Test(!pad.Next(default,target).HasAction,"hold for preview");
            pad.Up("Q",-target,15);
            var trigger=pad.Next(default,default);
            Test(trigger.Cast==(layout==Layout.Shift?Slot.D:Slot.Q) && trigger.Aim==-target,"fixed modifier and release aim");
            pad.Down(new("Q"),target,16,kael,kit);
            Test(pad.Down(new("MouseRight"),target,17,kael,kit).Aborted,"cancel without movement");
            pad.Up("Q",target,18);
            Test(!pad.Next(default,target).HasAction,"no cast on cancelled release");
            pad.Rejoin();pad.Up("MouseRight",target,18);
            Test(pad.Next(default,target).Number==1,"rejoin numbering");
            Test(!map.TrySet(Button.Use,new(guard),out var other) && other==Button.W,"binding conflict");
            Test(map.TrySet(Button.Service1,new("MouseXbutton1"),out _) &&
                map.Find(new("MouseXbutton1"))==Button.Service1,"mouse rebinding");
        }
    }

    sealed class Trial
    {
        public readonly Battle Sim=new();
        public readonly Unit Hero,Victim;
        public Trial(Kind hero,Loadout? kit=null,float range=2)
        {
            Hero=Sim.Spawn(hero,1,default,kit);
            Victim=Sim.Spawn(Kind.Trainer,2,new(range,0));Victim.Hp=Victim.MaxHp=3000;
        }
        public void Press(Slot slot,V? aim=null,int target=-1,V move=default)
        {
            Hero.Input=new(move,aim??Victim.At,slot,Number:Sim.Now+1,Selected:target);
            Sim.Advance();
        }
        public void Wait(int n)
        {
            for(int i=0;i<n;i++)Sim.Advance();
        }
        public void Time(int tick)=>Wait(tick-Sim.Now);
        public Field Rune(V where)
        {
            int target=Sim.Now+52;
            Press(Slot.W,where);Time(target);
            return Sim.Fields.Last(f=>f.Kind==FieldKind.Rune);
        }
        public void ThrowAt(Unit u,V target)
        {
            u.Input=new(default,target,Slot.Q);Sim.Advance();
        }
    }
    static void Timing()
    {
        foreach(int delay in new[]{9,10})
        {
            var t=new Trial(Kind.Kael);
            t.Hero.Timers[1]=delay+1;
            t.Press(Slot.Q);
            Test(t.Hero.LastAttempt.Result==(delay==9?Outcome.Buffered:Outcome.Cooldown),"queue edge");
            t.Wait(12);
            Test((t.Hero.Action.Slot==Slot.Q)==(delay==9),"queue duration");
        }
        var a=new Trial(Kind.Kael);
        a.Press(Slot.Q); a.Wait(11);a.Press(Slot.Q);
        Test(a.Hero.Queue.HasValue,"combo queued");
        a.Press(Slot.W);
        Test(a.Hero.Action.Slot==Slot.W && !a.Hero.Queue.HasValue,"guard replaces queued Q");
        Test(a.Hero.LastAttempt.Arrived==a.Hero.LastAttempt.Started,"direct response on tick");
        a=new Trial(Kind.Kael);
        a.Hero.LinkEnd=3; a.Hero.Link=a.Victim.Id;
        a.Hero.Timers[(int)Slot.E]=0;
        a.Hero.Action=new(){Slot=Slot.Dodge,End=6,Landed=true};
        a.Press(Slot.E);a.Wait(10);
        Test(a.Hero.Queue==null && a.Hero.LastAttempt.Result==Outcome.Expired && a.Sim.Shots.Count==0,"never convert expired recast");
        a.Press(Slot.W,new(float.NaN,0));
        Test(a.Hero.LastAttempt.Result==Outcome.Invalid,"reject nonfinite aim");
        a=new Trial(Kind.Kael);
        for(int i=0;i<3;i++){ Test(a.Sim.Disable(a.Hero,a.Victim,28),"control accepted");a.Wait(28>>i); }
        Test(!a.Sim.Disable(a.Hero,a.Victim,28),"control immunity");
        a.Wait(220);Test(a.Sim.Disable(a.Hero,a.Victim,28) && a.Victim.Stunned-a.Sim.Now==28,"control resets");
    }

    static void Kael()
    {
        var t=new Trial(Kind.Kael);
        var u=t.Hero;var v=t.Victim;
        t.Press(Slot.Q);t.Wait(9);
        Test(v.Hp==3000,"Q1 no early hit");
        t.Wait(1);Test(v.Hp==2939 && v.MarkedBy==u.Id,"Q1 tick 10 & mark");
        t.Time(21);t.Press(Slot.Q);t.Wait(9);
        Test(u.At.Y==0 && v.MarkEnd==0 && v.Hp==2860 && u.StepWindow>t.Sim.Now,"Q2 consumes cut and waits for input");
        for(int i=0;i<8;i++){u.Input=new(V.UnitY,v.At);t.Wait(1);}
        Test(u.At.Y>1.41f && u.StepWindow==0,"Q2 accelerates an intentional lateral step");
        t.Time(43);t.Press(Slot.Q);t.Wait(17);
        Test(v.Stunned==0,"A4 swaps launch");
        t.Time(65);t.Press(Slot.Q);t.Wait(10);
        Test(u.Action.Step==ActionStep.Follow && v.Hp==2692,"fourth thrust");
        t=new(Kind.Kael,Loadout.Template(2));
        t.Press(Slot.Q);t.Time(21);t.Press(Slot.Q);t.Time(42);t.Press(Slot.Q);t.Wait(17);
        Test(t.Victim.Stunned>t.Sim.Now,"original launcher");
        t=new(Kind.Kael);t.Hero.Window=14;t.Hero.Combo=1;t.Press(Slot.W);
        Test(!t.Sim.Hit(t.Victim,t.Hero,100) && t.Hero.Window>100,"counter keeps chain");
        t.Wait(9);
        Test(t.Victim.Hp==2898 && t.Hero.Stats.Parries==1,"counter contact");
        t=new(Kind.Kael,Loadout.Template(1));u=t.Hero;v=t.Victim;
        var ally=t.Sim.Spawn(Kind.Iven,1,new(-2,1.9f));
        t.Press(Slot.W);
        Test(!t.Sim.Push(v,u,new(1,0)),"stand against knockback");
        Test(!t.Sim.Hit(v,ally,88) && u.Action.Step!=ActionStep.Counter,"wide guard prevents ally hit");
        t.Wait(35);t.Press(Slot.E,ally.At,ally.Id);t.Wait(16);
        Test(u.Link==ally.Id && u.LinkEnd>0,"friendly chain");
        t=new(Kind.Kael,Loadout.Template(2),7);
        t.Press(Slot.E);t.Wait(25);
        Test(t.Victim.Revealed>t.Sim.Now,"chain reveal");
        t.Press(Slot.E);t.Wait(11);
        Test(t.Victim.At.X>7,"end shove");
        t=new(Kind.Kael,Loadout.Template(2),7);
        t.Press(Slot.E,new(-8,-5));t.Wait(29);
        Test(t.Hero.LinkEnd>t.Sim.Now && t.Hero.LinkAt==new V(-8,-5),"hook post");
        t.Press(Slot.E);t.Wait(3);
        t.Hero.Input=new(Battle.Side(t.Hero.Face),default);
        t.Sim.Advance();Test(t.Hero.Action.Ready && t.Hero.At.Length()<4,"cancel pull");
        t=new(Kind.Kael);t.Press(Slot.R);Test(t.Hero.LastAttempt.Result==Outcome.NoPower,"R gated");
        t.Hero.Gauge=100;t.Press(Slot.R);t.Wait(8);
        Test(t.Hero.Empowered==t.Sim.Now+480,"8s blade");
        t.Wait(480);Test(t.Hero.Empowered==t.Sim.Now,"blade expires");
        t=new(Kind.Kael);t.Press(Slot.D);t.Wait(10);
        Test(t.Victim.At.Y>1,"shoulder");
        t=new(Kind.Kael);
        var rival=t.Sim.Spawn(Kind.Iven,2,new(-4,0));
        t.ThrowAt(rival,default);t.Wait(7);t.Press(Slot.F);t.Wait(20);
        Test(t.Hero.Catch==0 && t.Hero.Hp==t.Hero.MaxHp && t.Sim.Shots.Count==0,"blade catch");
        t=new(Kind.Kael,Loadout.Template(1));ally=t.Sim.Spawn(Kind.Iven,1,new(-2,0));
        t.Press(Slot.D,ally.At,ally.Id);Test(t.Hero.LastAttempt.Result==Outcome.Consent,"swap requires consent");
        ally.Partner=true;t.Press(Slot.D,ally.At,ally.Id);t.Wait(10);
        Test(ally.At==default && t.Hero.At==new V(-2,0),"swap");
        t.Wait(10);t.Press(Slot.F);Test(t.Hero.Rooted>t.Sim.Now && t.Hero.Guard>t.Sim.Now,"brace");
        t=new(Kind.Kael,Loadout.Template(2),4);t.Press(Slot.D);t.Wait(10);
        Test(t.Victim.At.X<3,"bring back");
        t=new(Kind.Kael,Loadout.Template(2),4);t.Press(Slot.F,default);t.Wait(15);
        t.Victim.Target=0;t.Victim.At=new(2.46f,0); t.Sim.Push(t.Hero,t.Victim,new(-.2f,0));
        t.Victim.At=new(2.46f,0);t.Victim.Stunned=0;
        t.Victim.Action=new(){Slot=Slot.Dodge,Origin=t.Victim.At,To=default,Start=t.Sim.Now,End=t.Sim.Now+4};
        t.Wait(2);Test(t.Victim.Rooted>t.Sim.Now,"snare only crossing");
    }

    static void Iven()
    {
        var t=new Trial(Kind.Iven,range:7);
        t.Press(Slot.E);t.Wait(15);
        Test(t.Victim.Hp==2948 && t.Sim.Stones(t.Hero)==1 && t.Sim.ActiveThread(t.Hero)!=null,"E opens a thread");
        t=new(Kind.Iven,range:7);
        t.Rune(new(2,0));t.Rune(new(5,0));
        t.Press(Slot.D);t.Wait(9);t.Press(Slot.Q);t.Wait(11);
        Test(t.Sim.Shots.Count==3,"prism fan");
        t.Wait(13);
        Test(t.Victim.Hp==2859,"two charged crossings");
        t.Press(Slot.E);t.Wait(25);
        var pivot=t.Sim.Owned(t.Hero,FieldKind.Rune)!.A;
        var rotating=t.Sim.Owned(t.Hero,FieldKind.Rune,1)!;
        float reach=V.Distance(pivot,rotating.A);
        t.Press(Slot.E,pivot+V.UnitY*4);t.Wait(10);
        Test(V.Distance(rotating.A,pivot+V.UnitY*reach)<.001f && t.Hero.AltEnd==0,"turn once");
        t.Wait(12);t.Victim.At=new(2,1.5f);
        t.Press(Slot.R);t.Wait(48);
        Test(t.Sim.Owned(t.Hero,FieldKind.Rune)==null,"R consumes pair");
        int before=t.Victim.Hp;
        t.Wait(25);Test(t.Victim.Hp==before,"delay");
        t.Wait(1);Test(t.Victim.Hp==before-305,"center impact");
        t=new(Kind.Iven,range:6);var a=t.Rune(new(3,0));var b=t.Rune(new(9,0));
        t.Press(Slot.F,new(6,0));t.Wait(27);
        Test(a.A.X==6 && b.A.X==6 && t.Victim.Hp<=2922,"gather runes");
        t=new(Kind.Iven,Loadout.Template(1),5);
        a=t.Rune(new(3.55f,0));Test(t.Victim.Slow==a.Born+24 && t.Victim.Slow<t.Sim.Now,"slow only once on rim");
        t.Press(Slot.Q);t.Wait(18);Test(a.A.X>4.5f,"moving rune");
        t.Wait(10);t.Rune(new(8,0));t.Press(Slot.E);t.Wait(15);
        Test(t.Victim.At.Y>1.5f,"push from strand");
        t.Wait(10);t.Victim.At=new(6,0);t.Press(Slot.F);t.Wait(8);
        Test(t.Victim.At.Y<0,"reverse");
        t.Wait(15);t.Press(Slot.D,new(2,0));t.Wait(17);t.Press(Slot.Q,new(9,0));t.Wait(10);
        Test(t.Sim.Shots[0].At.Y>1,"side wind");
        t.Wait(13);t.Press(Slot.R);t.Wait(52);
        Test(t.Sim.Owned(t.Hero,FieldKind.Surge)!.A.Y!=0,"advancing surge");
        t=new(Kind.Iven,Loadout.Template(2),6);
        a=t.Rune(new(2,0));b=t.Rune(new(6,0));int expired=a.End;
        Test(t.Victim.Revealed>t.Sim.Now,"contact warning");
        t.Press(Slot.Q);t.Wait(22);Test(a.End>expired,"stabilize");
        var ally=t.Sim.Spawn(Kind.Kael,1,new(4,0));
        t.Press(Slot.E);t.Wait(15);Test(ally.Shield==63,"ally barrier");
        t.Wait(9);t.Press(Slot.R);t.Wait(48);
        var dome=t.Sim.Owned(t.Hero,FieldKind.Dome)!;
        Test(dome.Health>0,"dome core");
        var archer=t.Sim.Spawn(Kind.Iven,2,new(4,-4));
        for(int i=0;i<3;i++){t.ThrowAt(archer,dome.A);t.Wait(55);}
        Test(t.Sim.Owned(t.Hero,FieldKind.Dome)==null,"shatter core");
        t=new(Kind.Iven,Loadout.Template(2));
        var mage=t.Sim.Spawn(Kind.Iven,2,new(-6,0));t.ThrowAt(mage,default);
        t.Press(Slot.D,new(-2,0));t.Wait(30);
        Test(t.Sim.Shots.Count==0 && t.Hero.Hp==t.Hero.MaxHp && t.Sim.Fields.Single() is {Kind:FieldKind.Prism,Owner:0,Power:65} && t.Hero.Shield==38,"ward converts the intercepted shot to one echo");
        t.Rune(new(0,4));t.Press(Slot.F,new(0,4));
        Test(t.Hero.At.Y>3 && t.Sim.Owned(t.Hero,FieldKind.Rune)==null,"rift");
    }
    public static void Combat()
    {
        int start=checks;
        Training(); start=checks; ControlsTest();Timing();Kael();Iven();
        for(int i=0;i<Catalog.Available;i++)
        {
            if(Catalog.Sheeted((Kind)i))continue;
            for(byte a=0;a<6;a++)
            for(byte b=0;b<a;b++)
            for(int branch=0;branch<3;branch++)
            {
                var kit=Loadout.Template(branch) with {First=a,Second=b};
                Test(kit.Valid(),"pair "+kit);
                var t=new Trial((Kind)i,kit);
                Test(t.Hero.Kit!.SkillAt(Slot.D,kit)==t.Hero.Kit.Skills[4+a] &&
                    t.Hero.Kit.SkillAt(Slot.F,kit)==t.Hero.Kit.Skills[4+b],"pair resolves "+kit);
            }
        }
        Console.WriteLine($"OK  {checks-start} combat and controls checks. {Catalog.Available} kits × 15 pairs × 3 paths");
    }
}
