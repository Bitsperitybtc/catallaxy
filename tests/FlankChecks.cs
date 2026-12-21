#nullable enable
using System;
using System.Linq;
using Catallaxy.World;
using V=System.Numerics.Vector2;

internal static partial class Checks
{
    static void ShieldSides()
    {
        foreach(string variant in new[]{"halten","tauschen","finte","brechen","fesseln"})
        {
            var b=new Battle();
            var orren=b.Spawn(Kind.Orren,1,default);
            var nyra=b.Spawn(Kind.Nyra,2,new(2,0));
            for(int t=1;t<=53;t++)
            {
                if(t==1)nyra.Input=new(default,new(-2,0),Slot.W);
                if(t==19)orren.Input=new(default,nyra.At,Slot.W);
                if(t==20 && variant!="halten")nyra.Input=new(default,new(-2,0),Slot.E);
                if(t==27)
                {
                    if(variant=="finte")nyra.Input=new(default,new(-2,0),Slot.E);
                    if(variant=="brechen")b.Owned(nyra,FieldKind.Shadow)!.End=t;
                    if(variant=="fesseln")b.Disable(orren,nyra,10,true);
                }
                if(t==45)nyra.Input=new(default,orren.At,Slot.Q);
                b.Advance();
                if(t==52)Test(orren.Hp==orren.MaxHp,"Q no early contact");
            }
            int lost=orren.MaxHp-orren.Hp;
            Console.WriteLine($"FLANK {variant,-10} t={b.Now} x={nyra.At.X} facing={orren.Face.X} HP loss={lost} guard={orren.Stats.Absorbed} focus={nyra.Gauge} E ready={nyra.Timers[(int)Slot.E]}");
            Test(lost==(variant=="tauschen"?88:22),"guard sides "+variant);
            Test(orren.Gauge>0==(variant!="tauschen"),"charge only on guard");
            if(variant=="finte")Test(nyra.Timers[(int)Slot.E]<=b.Now,"return available on feint");
            if(variant=="tauschen")Test(b.Owned(nyra,FieldKind.Shadow)!.A==new V(2,0),"origin swap");
        }
    }
    public static void Flank()
    {
        int start=checks;
        ShieldSides();ShieldTests();ShadowTests();
        Console.WriteLine($"OK  {checks-start} flanking checks");
    }
}
