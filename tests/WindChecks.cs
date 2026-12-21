using System;
using System.Linq;
using Catallaxy.World;
using V=System.Numerics.Vector2;

internal static partial class Checks
{
    public static void CheckWind()
    {
        int initial=checks;
        using var store=new Archive(":memory:");
        var realm=new Realm(store);
        realm.SeedProvince();
        string profile=Identity();
        var wild=realm.Fauna.Single(u=>u.Kind==Kind.Moss && u.At==Windshift.Den);
        var guest=realm.Enter(profile,"Tamo",Kind.Tamo);
        var late=realm.Enter(Identity(),"Sera",Kind.Sera);
        var armed=realm.Enter(Identity(),"Orren",Kind.Orren);
        guest.Body.At=Windshift.Den+V.UnitY*2.7f;
        late.Body.At=Windshift.Den+V.UnitX*9.41f;
        armed.Body.At=guest.Body.At+V.UnitX;
        armed.Body.Contact=1;
        void Wait(int until){while(realm.Time<until)realm.Step();}
        Wait(121);
        Test(guest.Data.Bestiary[Kind.Moss].Seen==1,"ordinary observation first");
        Test(!guest.Data.Bestiary[Kind.Moss].Wind,"a glimpse is not the fold");
        Test(wild.Passive && !wild.InCombat(realm.Time),"the approach did not start combat");
        Wait(170);
        bool Recorded(Player p)=>p.Data.Bestiary[Kind.Moss].Wind;
        Test(Recorded(guest) && !Recorded(armed) && !Recorded(late),"quiet witness in range");
        Test(guest.Data.Experience==0 && guest.Data.Bestiary[Kind.Moss].Kills==0,"one line, no experience");
        Test(Windshift.Gust(realm.Time)==1 && Windshift.Direction(realm.Time)==1,"first front");
        late.Body.At=guest.Body.At;
        Wait(231);
        Test(Windshift.Gust(realm.Time)<.12f,"wind recedes");
        Wait(408+133);
        Test(!Recorded(armed),"later entry waits for the next turn");
        Wait(408+193);
        Test(Recorded(armed) && Recorded(late),"second gust and late arrival");
        Test(Windshift.Direction(realm.Time)==-1 && wild.Hp==wild.MaxHp,"untouched during the return");
        var copy=Wire.Read([..Wire.Public(realm,[]),..Wire.Private(guest)]);
        var framed=copy.Sim.At(wild.Id)!;
        Test(copy.You.Data.Bestiary[Kind.Moss].Wind && Windshift.Quiet(framed,copy.Sim.Now),"second view shares wind");
        wild.Target=guest.Body.Id;
        Test(!Windshift.Quiet(wild,realm.Time),"the combat stance wins");
        realm.Save();
        var resumed=new Realm(store).Enter(profile,"Tamo",Kind.Tamo);
        Test(Recorded(resumed),"field note after reopening");
        Test(!Wire.Decode<RecordBook>("{\"Seen\":1}"u8).Wind,"earlier journals default to unseen");
        Console.WriteLine($"WIND_OK tests={checks-initial} age={realm.Time} at={wild.At} kills={resumed.Data.Bestiary[Kind.Moss].Kills} hp={wild.Hp}");
    }
}
