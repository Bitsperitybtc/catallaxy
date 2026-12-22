#nullable enable
using System;
using System.Linq;
using Catallaxy.World;
using V=System.Numerics.Vector2;

internal static partial class Checks
{
    static void ShieldSides()
    {
        // Nyra's shade opens the unguarded back. Breaking the shade or
        // holding her in place keeps her in front of the shield.
        foreach(string variant in new[]{"halten","tauschen","brechen","fesseln"})
        {
            var b=new Battle();
            var orren=b.Spawn(Kind.Orren,1,default);
            var nyra=b.Spawn(Kind.Nyra,2,new(2,0));
            int thread=0;
            for(int t=1;t<=53;t++)
            {
                if(t==1)nyra.Input=new(default,new(-2,0),Slot.W);
                if(t==19)orren.Input=new(default,nyra.At,Slot.W);
                if(t==25 && variant=="brechen")b.Owned(nyra,FieldKind.Shadow)!.End=t;
                if(t==25 && variant=="fesseln")b.Disable(orren,nyra,10,true);
                if(t==27 && variant!="halten")nyra.Input=new(default,new(-2,0),Slot.W);
                if(t==44)foreach(var f in b.Fields)if(f.Kind==FieldKind.Shadow)f.End=t;
                if(t==45){thread=orren.MaxHp-orren.Hp;nyra.Input=new(default,orren.At,Slot.Q);}
                b.Advance();
            }
            int lost=orren.MaxHp-orren.Hp-thread;
            bool behind=variant=="tauschen";
            Test(nyra.At.X<0==behind,"swap "+variant);
            Test(lost>=28==behind,$"guard sides {variant} {lost}");
        }
    }
    public static void Flank()
    {
        int start=checks;
        ShieldSides();ShieldTests();
        Console.WriteLine($"OK  {checks-start} flanking checks");
    }
}
