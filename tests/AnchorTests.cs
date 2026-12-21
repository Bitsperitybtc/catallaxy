#nullable enable
using System;
using Catallaxy.World;
using V=System.Numerics.Vector2;

internal static partial class Checks
{
    internal static void Anchors()
    {
        int initial=checks,hits=0,gaps=0;
        foreach(bool practice in new[]{true,false})
        {
            var ring=new Ring();
            IGround map=practice?ring:new Province();
            float radius=practice?MathF.Sqrt(.72f):.8f;
            foreach(var post in practice?ring.Posts:Province.Posts)
            {
                var forward=post.X<0?-V.UnitX:V.UnitX;
                foreach(int side in new[]{-1,1})
                foreach(float d in new[]{5.2f,5.25f,5.3f,5.35f,5.4f,5.45f,5.5f,5.55f})
                foreach(float offset in new[]{-.003f,.003f})
                {
                    bool inside=offset<0;
                    var edge=post+V.UnitY*side*(radius+offset);
                    Test(map.Hook(edge,out _)==inside,"foot / circle edge");
                    V start=edge-forward*d;
                    var b=new Battle(map);
                    var kael=b.Spawn(Kind.Kael,1,start,Loadout.Template(2));
                    kael.Input=new(default,edge,Slot.E,Number:1);
                    for(int i=0;i<36;i++)b.Advance();
                    bool chain=kael.LinkEnd>b.Now && kael.Link<0 && kael.LinkAt==post;
                    b.FlightPath(start,forward,.4f,9.6f,.68f,true,out var marked);
                    Test(chain==inside && (marked==post)==inside,$"chain tangent {post} side={side} distance={d} delta={offset} expected={inside} got={chain} at={kael.At}");
                    if(chain)hits++;else gaps++;
                }
                // Without Kettenjäger II there is no attachment, even when
                // the projectile goes straight through the centre.
                var baseCase=new Battle(map);
                var plain=baseCase.Spawn(Kind.Kael,1,post-forward*5,Loadout.Template(0));
                plain.Input=new(default,post,Slot.E,Number:1);
                for(int i=0;i<36;i++)baseCase.Advance();
                Test(plain.LinkEnd==0,"anchor needs talent");
                var exit=new Battle(map);
                var escaping=exit.Spawn(Kind.Kael,1,post,Loadout.Template(2));
                escaping.Input=new(default,post-forward*5,Slot.E,Number:1);
                for(int i=0;i<36;i++)exit.Advance();
                Test(escaping.LinkEnd==0,"fire away from inside an anchor");
                foreach(int side in new[]{-1,1})
                foreach(float offset in new[]{-.003f,.003f})
                {
                    // Create fresh brush with W behind Fenna. The target
                    // can only qualify via the iron ring, not her own scent.
                    V aim=post+V.UnitY*side*(radius+offset);
                    var b=new Battle(map);
                    var fenna=b.Spawn(Kind.Fenna,1,post-forward*4.5f,Loadout.Template(1));
                    V origin=fenna.At;
                    fenna.Input=new(default,origin-forward*2,Slot.W,Number:1);
                    for(int i=0;i<38;i++)b.Advance();
                    Test(fenna.LastAttempt.Result==Outcome.Started && b.Owned(fenna,FieldKind.Brush)!=null,"brush from W");
                    fenna.Input=new(default,aim,Slot.F,Number:2);
                    for(int i=0;i<30;i++)b.Advance();
                    bool inBrush=offset<0;
                    Test(fenna.LastAttempt.Result==(inBrush?Outcome.Started:Outcome.Gap),"Buschlauf edge "+post);
                    Test(V.Distance(fenna.At,inBrush?aim:origin)<.025f,"Buschlauf landing "+fenna.At);
                }
            }
        }
        Console.WriteLine($"ANCHORS_OK checks={checks-initial} contact={hits} missed={gaps} gap=3mm");
    }
}
