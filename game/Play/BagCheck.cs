using System;
using Catallaxy.World;
using Godot;
using V=System.Numerics.Vector2;

namespace Catallaxy.Play;
internal partial class Playfield
{
    // One profile with every find exercises the inspection, selection,
    // map and book actions at each interface scale. Drops are tested in
    // combat separately, starting with an empty archive.
    void TestWisps()
    {
        int n=(Clock-1)/116,t=(Clock-1)%116;
        if(n==Keepsake.Auen.Length)
        {
            GD.Print($"WISP_OK n={n} checks={paperChecks}");CloseGame();return;
        }
        V[] starts=[new(-37,0),new(-92,-1),new(-20,-2),new(-13,59),new(-10,0),
            new(54,-2),new(66,2),new(94,1)];
        var item=Keepsake.Auen[n];
        if(t==0)
        {
            var bag=subject!.Data.Bag;
            bag.Items[item.Id]=new(2,Observation.Nest(item.Beast),2);
            bag.Latest=item.Id;
            Hero.At=Hero.Prev=starts[n];Hero.Face=V.UnitY;
            if(item.Id==Trinket.Cap)Hero.Hp=Hero.MaxHp/2;
            if(item.Id==Trinket.Sprout)
            {
                bag.Items[Trinket.Root]=new(1,Observation.Nest(Kind.Root));
                show!.PlaceBeast(Kind.Root,Observation.Nest(Kind.Root),true);
            }
        }
        var cmd=t switch {
            0 or 2=>new Request(Verb.Wear,t/2,(int)item.Id),
            93=>new Request(Verb.Emote,Index:(int)Gesture.Sit),
            _=>default
        };
        bool walking=t is >38 and <83;
        V move=walking?V.UnitX:V.Zero;
        show!.Submit(subject!,new(new(move,Hero.At+move,Number:Clock),cmd));
        show.Step();reelFrame=Wire.Inspect(show,subject!);
        Land!.Visit(Hero.At,Time);Present(t==0);
        if(t is 33 or 65 or 111)
        {
            var pet=Figures[Hero.Id].Friend;
            if(pet==null || !pet.Stage.Visible || pet.Item.Id!=item.Id || !Province.Open(pet.Position))
                GD.PushError($"WISP_FAIL {item.Id} t={t} at={Hero.At} pet={pet?.Position}");
            else paperChecks++;
            Snap(item.Id+"-"+t);
        }
    }

    void BagCheck()
    {
        void Need(bool condition,string detail)
        {
            if(condition){paperChecks++;return;}
            GD.PushError($"PAPER_FAIL {detail} t={Clock} scale={Config.Interface} tap={Pointer} layer={Pad.Panel}");
            GetTree().Quit(1);
        }
        void Tap(float x,float y)
        {
            PointerAt(ui.MapPixel(new(x,y)));
            Need(ui.Click(Pointer),"miss");
            PointerAt(new(1412,801));
        }
        var data=subject!.Data;
        var bag=data.Bag;
        if(Clock==1){ui.BrowseBag(true);Open(Layer.Guide);}
        if(Clock==5)Snap("Leer");
        if(Clock==7)
        {
            foreach(var item in Keepsake.Auen)
            {
                data.Bestiary[item.Beast]=new(){Seen=1,Kills=3};
                bag.Items[item.Id]=new(3,Observation.Nest(item.Beast),2);
            }
            bag.Latest=Trinket.Feather;
        }
        if(Clock>=10)
        {
            int index=(Clock-10)/29,step=(Clock-10)%29;
            if(index==Keepsake.Auen.Length)
            {
                GD.Print($"PAPER_OK {paperChecks} goods={index} scale={Config.Interface}");CloseGame();return;
            }
            var item=Keepsake.Auen[index];
            if(step==0)Tap(260+143*(index%4),286+149*(index/4));
            if(step==2){Need(ui.Studying==item.Id,"browse "+item.Name);Tap(987,445);}
            if(step==4){Need(bag.Worn==item.Id,"wear "+item.Name);Tap(1158,538);}
            if(step==6)Need(bag.Wisp==item.Id,"wisp "+item.Name);
            if(step==9)Snap("Beutel-"+item.Id);
            if(step==10)Tap(904,644);
            if(step==13)
            {
                Need(ui.InVale && Pad.Panel==Layer.Map && ui.Chosen==Observation.Nest(item.Beast),"map "+item.Name);
                Open(Layer.Guide);
            }
            if(step==15)Tap(1126,638);
            if(step==17)
            {
                Need(ui.InVale && Pad.Panel==Layer.Map,"host "+item.Name);Open(Layer.Guide);
            }
            if(step==20)Tap(821,126);
            if(step==22)
            {
                Need(!ui.BrowsingBag,"guide");
                Tap(682,128);
            }
            if(step==24)
            {
                Need(ui.BrowsingBag && ui.Studying==Trinket.Feather,"latest");
                Tap(241+143*(index%4),288+149*(index/4));
            }
            if(step==26)Tap(1047,441);
            if(step==28)Need(bag.Worn==0 && bag.Wisp==item.Id,"unwear");
        }
        show!.Submit(subject,new(new(default,default,Number:Clock),Outgoing));Outgoing=default;
        show.Step();reelFrame=Wire.Inspect(show,subject);
        Land!.Visit(Hero.At,Time);Present(false);
    }
}
