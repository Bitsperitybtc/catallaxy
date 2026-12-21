#nullable enable
using System;
using System.Linq;
namespace Catallaxy.World;

// Rebuild a paired run from its public scenario parameters. Each battle
// tick is still played by the actual game rules. No result is prescribed.
public sealed class SiegeReplay
{
    readonly Realm realm;
    readonly Player[] people;
    readonly SiegePilot[] pilots;
    readonly War war;
    readonly Siege fort;
    readonly Kind[] left,right;
    public Realm World=>realm;
    public War War=>war;
    public Kind[] Left=>left;
    public Kind[] Right=>right;
    public int Age=>realm.Time-war.Start;

    public SiegeReplay(Archive store,int seed,bool small,Strategy attack,Strategy defense,int reverse,
        string? attackers=null,string? defenders=null)
    {
        realm=new Realm(store){LobbyTicks=3,SiegeLobbyTicks=3,MatchSeed=seed,AttackPlan=attack,DefensePlan=defense};
        // Explicit mirrored teams per seed. The two outside participants
        // submit through the same endpoint used by connected clients.
        int n=small?4:16;
        var rng=new Random(83071+seed*179);
        left=Enumerable.Range(0,n).Select(k=>(Kind)((k+seed)%8)).ToArray();
        right=Enumerable.Range(0,n).Select(k=>(Kind)((k+seed+4)%8)).ToArray();
        rng.Shuffle(left);rng.Shuffle(right);
        if(reverse==1)(left,right)=(right,left);
        realm.ChooseBot=(side,seat)=>(side==War.West?left:right)[seat];
        var red=realm.Enter(Guid.NewGuid().ToString("N"),"Nacht",left[0]);
        var blue=realm.Enter(Guid.NewGuid().ToString("N"),"Morgen",right[0]);
        people=new[]{red,blue};
        if(attackers!=null && defenders!=null)
        {
            void Guild(Player p,string name)=>realm.Submit(p,new(new(default,default,Number:1),
                new(realm.Data.Guilds.ContainsKey(name)?Verb.JoinGuild:Verb.CreateGuild,Text:name)));
            Guild(red,attackers);Guild(blue,defenders);realm.Step();
            if(red.Data.Guild!=attackers || blue.Data.Guild!=defenders)
                throw new InvalidOperationException("Gildenzugehörigkeit fehlt");
        }
        pilots=[new(seed*521+1,Approach.Press,attack,seed),new(seed*521+2,Approach.Press,defense,seed/2)];
        for(int i=0;i<2;i++)
            realm.Submit(people[i],new(new(default,default,Number:people[i].Ack+1),new(small?Verb.SiegePractice:Verb.JoinSiege,
                Index:i+War.West,Build:Loadout.Template(seed%3))));
        realm.Step();
        war=realm.Match!;
        fort=war.Fort!;
    }
    public void Next()
    {
        if(realm.Match!=null)
            for(int i=0;i<2;i++)realm.Submit(people[i],pilots[i].Decide(realm.Sim,people[i].Body,0,war.Id,war.Start,fort.View()));
        realm.Step();
    }
}
