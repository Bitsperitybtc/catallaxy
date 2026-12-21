using System;
using Catallaxy.World;
using V=System.Numerics.Vector2;

internal static partial class Checks
{
    static int OverTheTop(Kind hero,bool reverse,bool low,bool populated,int start)
    {
        using var archive=new Archive(":memory:");
        var state=archive.Read();state.Tick=start;archive.Save(state,[]);
        var world=new Realm(archive);
        if(populated)world.SeedProvince();
        var p=world.Enter(Identity(),hero.ToString(),hero);
        var u=p.Body;
        var path=low?Switchbacks.Low:Switchbacks.High;
        u.At=u.Prev=reverse?path[^1]:path[0];
        int leg=0,rough=0,seen=0;
        float actual=0;
        while(world.Time-start<3200 && u.Alive)
        {
            var move=Switchbacks.Walk(u.At,ref leg,reverse,low);
            if(move==default)break;
            if(Province.Talus(u.At))rough++;
            var beginning=u.At;
            world.Submit(p,new(new(move,u.At+move,Number:p.Ack+1)));
            world.Step();
            actual+=V.Distance(u.At,beginning);
            if(u.InCombat(world.Time))seen++;
        }
        int time=world.Time-start;
        Console.WriteLine($"{hero,-5} {(reverse?"west":"east")} route={(low?"road":"high")} start={start} animals={populated} t={time} dist={actual:0.00} rough={rough} contact={seen} lp={u.Hp} at {u.At}");
        Test(leg==path.Length && u.Alive,$"route interrupted at {u.At}");
        Test(low?rough>500:rough==0,"choice of footing");
        if(populated)Test(seen==0 && u.Hp==u.MaxHp,"safe on marked trail in this run");
        return time;
    }

    public static void CheckPass()
    {
        var top=Switchbacks.High;
        var main=Switchbacks.Low;
        Test(top[0]==main[0] && top[^1]==main[^1],"same start and end");
        Test(Switchbacks.Length(top)>Switchbacks.Length(main)+12,"real detour");
        int bends=0;
        float last=1;
        for(int i=1;i<top.Length;i++)
        {
            float dx=top[i].X-top[i-1].X;
            if(dx<0 && last>=0)bends++;
            last=dx;
            var normal=Battle.Side(V.Normalize(top[i]-top[i-1]));
            for(int side=-1;side<=1;side++)
            {
                var off=normal*side*1.05f;
                Test(Footpath.Clear(top[i-1]+off,top[i]+off),"clear strip");
                Test(!Province.Talus(top[i]+off),"beyond talus");
            }
        }
        Console.WriteLine($"PASS curves={bends} high={Switchbacks.Length(top):0.00}m road={Switchbacks.Length(main):0.00}m");
        Test(bends>=3,"three turns");
        foreach(bool reverse in new[]{false,true})
        {
            int usual=OverTheTop(Kind.Liora,reverse,true,false,1207);
            int higher=OverTheTop(Kind.Liora,reverse,false,false,1207);
            Test(higher+60<usual,"longer detour saves a second on foot");
            Console.WriteLine($"difference={usual-higher} saved={(usual-higher)/60f:0.00}s");
            for(int i=0;i<8;i++)
                OverTheTop((Kind)i,reverse,false,true,1207+1640*i);
        }
    }
}
