#nullable enable
using System;
using System.Linq;
using Catallaxy.World;
using V=System.Numerics.Vector2;

internal static partial class Checks
{
    internal static void Footwork()
    {
        int initial=checks;
        // Test the three exact boundary steps before and after commitment
        // with both melee contact and travelling shots.
        foreach(var kind in new[]{Kind.Kael,Kind.Iven,Kind.Liora,Kind.Sera,Kind.Nyra,Kind.Orren,Kind.Fenna,Kind.Tamo})
        foreach(var edge in new[]{InputEdge.Stop,InputEdge.Move})
        for(int delta=-1;delta<=1;delta++)
        {
            var b=new Battle{Adventure=kind==Kind.Fenna};
            var u=b.Spawn(kind,1,default);
            var v=b.Spawn(Kind.Trainer,2,new(2,0));
            u.Input=new(default,v.At,Attack:true,Number:1,Selected:v.Id,Edge:InputEdge.Attack);
            int contacts=0,damage=0;
            void Frame()
            {
                b.Advance();
                foreach(var e in b.Events)
                    if(e.Spark==Spark.Contact && e.Actor==u.Id && e.Target==v.Id)
                        {contacts++;damage+=e.Amount;}
            }
            Frame();
            int at=u.Action.Impact+delta;
            int next=u.Timers[(int)Slot.Basic];
            Test(u.Action.Slot==Slot.Basic && next==1+u.Kit!.Interval,"fresh strike "+kind);
            while(b.Now<at-1)Frame();
            var cmd=new Order(edge==InputEdge.Stop?default:-V.UnitY,v.At,Number:at,Edge:edge);
            Test(Wire.ReadOrder(Wire.Submit(new(cmd))).Command==cmd,"motion wire");
            u.Input=cmd;Frame();
            Test(b.Events.Any(x=>x.Spark==Spark.Cancel)==(delta<0),"commit boundary "+kind+" "+edge+" "+delta);
            if(delta<0)
            {
                Test(u.Action.Ready && u.Timers[(int)Slot.Basic]==at+5 && b.Shots.Count==0,"early feint has a cost");
                Test(u.At.Y<0==(edge==InputEdge.Move),"move immediately only on order");
            }
            else Test(u.Timers[(int)Slot.Basic]==next,"cannot refund a committed hit");
            while(b.Now<next-1)Frame();
            // The lynx has its own action cycle and a separate source of damage.
            Test(contacts==(delta>=0?1:0),"contact exactly once, never on a feint "+kind);
            Test(damage==contacts*u.Kit!.Attack,$"single attack damage {kind} {delta} {damage} vs {u.Kit.Attack}");
        }
        {
            var b=new Battle();
            var u=b.Spawn(Kind.Kael,1,default);
            var near=b.Spawn(Kind.Trainer,2,new(1.6f,-.5f));
            var far=b.Spawn(Kind.Trainer,2,new(2.42f,.5f));
            Test(AttackSearch.Pick(b,u,new(4,1),2.77f)==far,"prioritize cursor");
            far.Invisible=100;
            Test(AttackSearch.Pick(b,u,far.At,2.77f)==near,"no acquisition in stealth");
            far.Invisible=0;near.Invulnerable=true;
            Test(AttackSearch.Pick(b,u,near.At,2)==null,"no hidden range extension");
            near.Invulnerable=false;
            u.Input=new(default,far.At,Attack:true,Selected:far.Id,Edge:InputEdge.Attack);
            for(int i=0;i<15;i++)b.Advance();
            Test(far.Hp<far.MaxHp && near.Hp==near.MaxHp,"explicit target over nearest in arc");
            u.Timers[(int)Slot.Q]=b.Now+5;
            u.Input=new(default,far.At,Slot.Q,Number:16);b.Advance();
            Test(u.Queue!=null,"buffer");
            u.Input=new(default,far.At,Number:17,Edge:InputEdge.Stop);b.Advance();
            Test(u.Queue==null,"stop clears outstanding input");
            for(int i=0;i<23;i++)b.Advance();
            Test(u.Action.Ready && u.Combo==0,"no latent strike after stop");
            Test(!new Order(default,default,Edge:(InputEdge)255).Finite,"reject invalid intent");
        }
        foreach(Profile profile in Enum.GetValues<Profile>())
        foreach(Layout layout in Enum.GetValues<Layout>())
        {
            var keys=new Keymap(profile,layout);
            var old=keys.Keys.ToDictionary();
            var attack=old[Button.AttackMove];old.Remove(Button.AttackMove);
            old[Button.Use]=attack;
            Test(keys.Restore(old) && keys.Find(attack)==Button.Use && keys.Keys.ContainsKey(Button.AttackMove),
                "legacy map retains prior choice and gains a unique new chord");
            var pad=new Controls(keys);
            var hero=Catalog.Get(Kind.Kael);
            void Down(Button key)=>pad.Down(keys.Keys[key],V.UnitX,2,hero,Loadout.Template(1));
            Down(Button.Basic);
            Test(pad.Next(default,default).Edge==InputEdge.Attack && pad.Next(default,default) is {Attack:true,Edge:InputEdge.None},
                "held attack is distinct from initial press");
            Down(Button.Stop);
            Test(pad.Next(default,default) is {Attack:false,Edge:InputEdge.Stop} && !pad.AttackHeld,"explicit stop blocks held inputs");
            pad.Clear();pad.ReleaseMissing(_=>false);
            Down(Button.Basic);Down(Button.Move);
            Test(pad.Next(V.UnitY,default) is {Attack:false,Edge:InputEdge.Move},"last pointer order wins");
            pad.Clear();pad.ReleaseMissing(_=>false);
            Down(Button.Move);Down(Button.Basic);
            Test(pad.Next(V.UnitY,default) is {Attack:true,Edge:InputEdge.Attack},"same tick reverse");
            pad.Clear();pad.ReleaseMissing(_=>false);
            Down(Button.AttackMove);
            Test(pad.RangeHeld && pad.Next(default,V.UnitX).Edge==InputEdge.Move,"attack move is remappable");
        }
        // Send the same held order through the world and presentation
        // paths. Both must keep drawing across the travel axis.
        {
            using var store=new Archive(":memory:");
            var world=new Realm(store);
            var archer=world.Enter(Identity(),"Edda",Kind.Liora);
            var actor=archer.Body;
            var target=actor.At+V.UnitX*5;
            var display=new Playback();
            V start=actor.At;
            for(int i=1;i<=44;i++)
            {
                var order=new Order(-V.UnitY,target,Number:i,Drawing:true);
                world.Submit(archer,Wire.ReadOrder(Wire.Submit(new(order))));
                world.Step();
                var packet=Wire.Public(world,world.Sim.Events).Concat(Wire.Private(archer)).ToArray();
                var copy=Wire.Read(packet);
                display.Receive(copy);
                display.Step(order with {Number=i+1},true);
                Test(actor.DrawFrom>0 && actor.Peak==copy.Me.Peak,"visible draw");
                Test(V.Dot(actor.Face,V.Normalize(target-actor.At))>.9999f,"world aims across movement");
                Test(V.Dot(copy.Me.Face,V.Normalize(target-copy.Me.At))>.9999f,"predicted lateral draw");
            }
            Test(actor.Gauge==100 && V.Distance(start,actor.At)>1.8f,"span while moving");
            world.Submit(archer,new(new(-V.UnitY,target,Slot.Q,Number:45)));
            world.Step();
            Test(actor.Action is {Slot:Slot.Q,Charge:100},"draw changes into a fully charged shot");
        }
        Console.WriteLine($"FOOTWORK_OK checks={checks-initial} classes=8 commitment=-1,0,+1 layouts=6");
    }
}
