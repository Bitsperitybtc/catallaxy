using System;
using System.Numerics;
using Catallaxy;

static void Require(bool ok,string name)
{
    if(!ok)throw new Exception(name);
    Console.WriteLine("OK  "+name);
}

static Duel Practice()
{
    var match=new Duel();
    match.Kael.Position=Vector2.Zero;
    match.Veyra.Position=new(2.4f,0);
    match.Veyra.Begin(Act.Stun,new(0,800),-Vector2.UnitX,match.Veyra.Position);
    return match;
}
static void Steps(Duel d,int n)
{
    for(int i=0;i<n;i++)d.Step(default);
}
static Duel Threat(Ability response,int untilImpact)
{
    var d=Practice();
    d.Veyra.Begin(Act.Sweep,new(untilImpact,44,3,1.8f,80),-Vector2.UnitX,d.Veyra.Position);
    d.Step(new(default,Vector2.UnitX,response,true));
    Steps(d,untilImpact-1);
    return d;
}

if(args is ["--checkpoint-tcp"]){Checks.MovingWhileWriting();return;}
if(args is ["--lake-data",var lakeFile]){Checks.LakeChart(lakeFile);return;}
if(args is ["--lake-walk",var lakeHero,var lakeCount,var lakeTrial]){Checks.VisitLake(Enum.Parse<Catallaxy.World.Kind>(lakeHero),int.Parse(lakeCount),lakeTrial);return;}
if(args is ["--lake"]){Checks.LakeSignal();return;}
if(args is ["--lake-floor"]){Checks.LakeFloor();return;}
if(args is ["--finds"]){Checks.Finds();return;}
if(args is ["--lowland"]){Checks.Lowland();return;}
if(args is ["--corners"]){Checks.Houses(256);return;}
if(args is ["--houses"]){Checks.Houses();return;}
if(args is ["--atlas-growth"]){Checks.AtlasChecks();return;}
if(args is ["--fieldwalk"]){Checks.BellwalkChecks();return;}
if(args is ["--vale"]){Checks.RegionPaths();return;}
if(args is ["--vale-data",var outputMap]){Checks.RegionData(outputMap);return;}
if(args is ["--anchors"]){Checks.Anchors();return;}
if(args is ["--footfall"]){Checks.FootfallChecks();return;}
if(args is ["--travel-saves"]){Checks.TravelSaves();return;}
if(args is ["--checkpoints"]){Checks.LiveCheckpoints();return;}
if(args is ["--competition"]){Checks.Competition();return;}
if(args is ["--sparring"]){Checks.SparringTests();return;}
if(args is ["--song-duels",var songOffset]){Checks.SongDuels(int.Parse(songOffset));return;}
if(args is ["--song-duels"]){Checks.SongDuels();return;}
if(args is ["--loom-duels",var loomOffset]){Checks.LoomDuels(int.Parse(loomOffset));return;}
if(args is ["--loom-duels"]){Checks.LoomDuels();return;}
if(args is ["--steel-duels"]){Checks.SteelDuels();return;}
if(args is ["--wind-duels"]){Checks.WindDuels();return;}
if(args is ["--study-book"]){Checks.StudyProposals();return;}
if(args is ["--notes"]){Checks.Tooltips();return;}
if(args is ["--rivals"]){Checks.Rivals();return;}
if(args is ["--balance",.. var bargs]) { Tournament.Run(bargs); return; }
if(args is ["--interrupt",var file,var stage]) { Checks.AbortWrite(file,stage); return; }
if(args is ["--evening"]){Checks.Journeys(true);return;}
if(args is ["--notices"]){Checks.NoticesLoopback();return;}
if(args is ["--lessons"]){Checks.Lessons();return;}
if(args is ["--song"]){Checks.SongTests();return;}
if(args is ["--loom"]){Checks.LoomTests();return;}
// One or more groups by method name, so a long suite can be split over cores.
if(args is ["--only",.. var groups])
{
    foreach(string group in groups)
    {
        var method=Array.Find(typeof(Checks).GetMethods(System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Public),
            m=>m.Name==group)??throw new ArgumentException(group);
        method.Invoke(null,Array.ConvertAll(method.GetParameters(),p=>p.HasDefaultValue?p.DefaultValue:p.ParameterType==typeof(bool)?false:null));
    }
    return;
}
if(args is ["--mage"]){MageProbe.Run();return;}
if(args is ["--nyra-skill"]){SkillGap.Run();return;}
if(args is ["--nyra"]){Checks.ShadowTests();return;}
if(args is ["--steel"]){Checks.Steel();return;}
if(args is ["--archer"]){Checks.WindTests();return;}
if(args is ["--impact"]){Checks.Impacts();return;}
if(args is ["--footwork"]){Checks.Footwork();return;}
if(args is ["--walk"]){Checks.Walking();return;}
if(args is ["--map"]){Checks.CardTests();return;}
if(args is ["--bells",var second,..var variation]){Checks.Chimes(int.Parse(second),variation.Contains("hold"));return;}
if(args is ["--bells"]){Checks.Chimes();return;}
if(args is ["--keys-online",var keySeed]){Checks.KeysOnline(int.Parse(keySeed));return;}
if(args is ["--settings"]){Checks.SettingsTests();return;}
if(args is ["--pref-write",var directory,var num]){Checks.SettingsWriter(directory,int.Parse(num));return;}
if(args is ["--bindings"]){Checks.BindingTests();return;}
if(args is ["--profiles"]){Checks.ProfileTests();return;}
if(args is ["--chain"]){Checks.ChainTests(true);return;}
if(args is ["--drill"]){Checks.DrillTests();return;}
if(args is ["--wind"]){Checks.CheckWind();return;}
if(args is ["--pass"]){Checks.CheckPass();return;}
if(args.Length>0 && args[0]=="--siege-run"){SiegeBench.Run(args[1..]);return;}
if(args is ["--siege-load",var port,var results,var seconds,..var options])
{
    SiegeLoad.Run(int.Parse(port),results,int.Parse(seconds),options);return;
}
if(args is ["--siege-cut",var dbFile,var cut]){Checks.CheckFortress(false,dbFile,cut);return;}
if(args is ["--siege-recovery"]){Checks.SiegeRecovery();return;}
if(args is ["--signature"]){Checks.Signatures();return;}
if(args is ["--breach"]){Checks.GateCheck();return;}
if(args is ["--siege"]){Checks.SiegeTests();return;}
if(args is ["--bridge"]){Checks.BridgeTests();return;}
if(args is ["--mountain"]){Checks.Mountain();return;}
if(args is ["--whale"]){Checks.CloudTests();return;}
if(args is ["--court"]){Checks.CourtTests();return;}
if(args is ["--places"]){Checks.Places();return;}
if(args is ["--trek",var person]){Checks.Treks(true,Enum.Parse<Catallaxy.World.Kind>(person));return;}
if(args is ["--trek"]){Checks.Treks(false);return;}
if(args is ["--records"]){Checks.Records();return;}
if(args is ["--mill-fixture",var millDir]){Checks.AtMill(millDir);return;}
if(args is ["--lift-fixture",var outDir]){Checks.AtLift(outDir);return;}
if(args is ["--foundry",var who]){Checks.FurnaceTrials(who);return;}
if(args is ["--foundry"]){Checks.FurnaceTrials();return;}
if(args is ["--hike"]){Checks.Hike();return;}
if(args is ["--wild"]){Checks.NatureChecks();return;}
if(args is ["--talents"]){Checks.TalentNodes(true);return;}
if(args is ["--paths"]){Checks.RoadSigns();return;}
if(args is ["--trailcraft"]){Checks.Trailcraft();return;}
if(args is ["--shelter"]){Checks.TrailSkills();return;}
if(args is ["--retinue"]){Checks.Retinue();return;}
if(args is ["--flank"]){Checks.Flank();return;}
if(args is ["--roles"]){Checks.Voices();return;}
if(args is ["--community"]){Checks.Company();return;}
if(args is ["--party"]){Checks.Pack();return;}
if(args is ["--party-trace"]){Checks.Pack(true);return;}
if(args is ["--help-route"]){Checks.Strangers();return;}
if(args is ["--transfer"]){Checks.LeaveArena();return;}
if(args is ["--wire"]){Checks.WireContract();return;}
if(args is ["--network"]){Checks.NetworkRound();return;}
if(args is ["--cloud-clients"]){Checks.CloudClients();return;}
if(args is ["--record-duel",var path]) { DuelReplay.Record(path); return; }
DuelReplay.Check(args is ["--measure-duel"]);
Checks.Combat();
Checks.ShadowTests();
Checks.ElementTests();
Checks.Tooltips();
Checks.StudyProposals();
Checks.Rivals();
Checks.SparringTests();
Checks.Competition();
Checks.Voices();
Checks.TalentNodes();
Checks.TrailSkills();
Checks.Trailcraft();
Checks.RoadSigns();
Checks.Company();
Checks.Pack();
Checks.WorldTests();
Checks.Anchors();
Checks.RegionPaths();
Checks.BellwalkChecks();
Checks.AtlasChecks();
Checks.Lowland();
Checks.Finds();
Checks.LakeFloor();
Checks.LakeSignal();
Checks.Houses();
Checks.LiveCheckpoints();
Checks.FootfallChecks();
Checks.TravelSaves();
Checks.NatureChecks();
Checks.Hike();
Checks.Mountain();
Checks.Records();
Checks.FurnaceTrials();
Checks.CloudTests();
Checks.CourtTests();
Checks.Places();
Checks.WireContract();
Checks.NoticesSequence();
Checks.CardTests();
Checks.CheckPass();
Checks.CheckWind();
Checks.DrillTests();
Checks.ChainTests();
Checks.ProfileTests();
Checks.BindingTests();
Checks.Footwork();
Checks.Impacts();
Checks.Steel();
Checks.LoomTests();
Checks.SongTests();
Checks.WindTests();
Checks.Lessons();
Checks.Walking();
Checks.SettingsTests();
Checks.Journeys(false);
Checks.BridgeTests();
Checks.SiegeTests();
Checks.GateCheck();
Checks.Signatures();
var d=new Duel();
Steps(d,250);
Require(d.Mode==Mode.Ready && d.Tick==0,"no combat before input");
d=Practice();
int hp=d.Veyra.Health;
d.Step(new(default,Vector2.UnitX,Ability.Q));
Steps(d,9);
Require(d.Veyra.Health==hp,"windup");
d.Step(default);
Require(d.Veyra.Health==hp-61,"first Q connects on frame ten");
d.Step(new(default,Vector2.UnitX,Ability.Q));
Steps(d,12);
Require(d.Combo==1,"Q respects cooldown");
d.Step(new(default,Vector2.UnitX,Ability.Q));
Steps(d,4);
Require(d.Kael.Action==Act.Reverse,"buffered recast");
Steps(d,22);
d.Step(new(default,Vector2.UnitX,Ability.Q));
Steps(d,20);
Require(d.Veyra.Lift>1 && d.Veyra.Action==Act.Stun && d.Combo==0,"third Q launches");
d=Practice();
d.Step(new(default,-Vector2.UnitX,Ability.Q));
Steps(d,111);
Require(d.Veyra.Health==hp && d.Combo==0,"aim matters and chain expires");
d=Threat(Ability.Guard,9);
Require(d.Parries==1 && d.Kael.Health==d.Kael.MaxHp,"precise parry");
Steps(d,17);
Require(d.Veyra.Health==hp-102,"parry counter hits once");
Require(Threat(Ability.Guard,16).Kael.Health<560,"early parry punished");
Require(Threat(Ability.Dash,5).Kael.Health==560,"dash immunity");
d=Practice();
d.Kael.Position=new(-5,0);
d.Step(new(default,Vector2.UnitX,Ability.Chain));
Steps(d,26);
Require(d.Link>0,"chain attaches");
d.Step(new(default,Vector2.UnitX,Ability.Chain));
Steps(d,14);
Require(d.Link==0 && Vector2.Distance(d.Kael.Position,d.Veyra.Position)<1.6f,"E pulls Kael");
d=Practice();
d.Step(new(default,-Vector2.UnitX,Ability.Chain));
Steps(d,35);
Require(d.Link==0 && d.HookLife==0,"missed hook expires");
d=Practice();
d.Step(new(default,Vector2.UnitX,Ability.Awaken));
Require(!d.Empowered,"ultimate requires momentum");
d.Momentum=100;
d.Step(new(default,Vector2.UnitX,Ability.Awaken));
Require(d.Empowered && d.Momentum==0,"ultimate consumes momentum");
Steps(d,480);
Require(!d.Empowered,"ultimate lasts eight seconds");
d=Practice();
d.Veyra.Begin(Act.Thrust,new(33,50,5,.82f,92),-Vector2.UnitX,new(-1,0));
Require(Duel.Covers(d.Veyra,Vector2.Zero) && !Duel.Covers(d.Veyra,Vector2.UnitY),"thrust lane boundaries");
d.Veyra.Begin(Act.Smash,new(36,77,2.5f,MathF.PI,118),-Vector2.UnitX,Vector2.Zero);
Require(Duel.Covers(d.Veyra,new(2.5f,0)) && !Duel.Covers(d.Veyra,new(2.51f,0)),"slam radius");
d=new Duel();
d.Step(new(default,d.Veyra.Position,Ability.None,true));
Steps(d,3000);
Require(d.Mode==Mode.Lost,"inactive player loses");

int[] wins=new int[4];
for(int strategy=0;strategy<4;strategy++)
for(int trial=0;trial<40;trial++)
{
    d=new Duel(83+trial);
    for(int t=0;t<2700 && d.Mode is not (Mode.Lost or Mode.Won);t++)
    {
        var v=d.Veyra.Position-d.Kael.Position;
        bool approach=v.Length()>2.31f;
        var key=strategy>0 && v.Length()<3.25 && t%10==0?Ability.Q:Ability.None;
        if(strategy>=2 && d.Momentum>=100)key=Ability.Awaken;
        if(strategy>=3 && d.Veyra.Winding && d.Veyra.Motion.Impact-d.Veyra.Frame==6)key=Ability.Guard;
        d.Step(new(approach?v:default,d.Veyra.Position,key,!approach));
        foreach(var f in new[]{d.Kael,d.Veyra})
            if(!(Vector2.Distance(f.Position,Duel.Bound(f.Position))<.001f))throw new Exception("outside arena");
    }
    if(d.Mode==Mode.Won)wins[strategy]++;
}
Console.WriteLine("Wins / 40 (attack, +Q, +R, +timed guard) = "+string.Join(", ",wins));
Require(wins[0]==0 && wins[3]>wins[2],"timing beats attack spam");
d=new Duel(83);
for(int t=1;t<=800;t++)d.Step(Sparring.Input(d,t));
Require(d.Mode==Mode.Won && d.Parries>0,"playable demo wins");
