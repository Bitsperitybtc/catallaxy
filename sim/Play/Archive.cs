#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Text.Json;
using System.Text.Json.Serialization;
using V=System.Numerics.Vector2;

namespace Catallaxy.World;
public enum Stone:byte { Town, Meadow, Shrine, Pines, Quarry, Ridge, Foundry, Keep }
public enum WarMode:byte { Peace, Bridge, Siege, Duel }
public record Chronicle(long Event,int Tick,string Title,string Detail);
public record RecordBook
{
    public int Kills {get;set;}
    public int Seen {get;set;}
    public int Counters {get;set;}
    public int Weathers {get;set;}
    [JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingDefault)] public bool Wind {get;set;}
}
public sealed class Character
{
    public long Id {get;set;}
    public string Name {get;set;}="";
    public Kind Kind {get;set;}
    public int Experience {get;set;}
    [JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingDefault)] public long Sound {get;set;}
    public Pouch Bag {get;set;}=new();
    public int Health {get;set;}
    public V Position {get;set;}
    public Stone Home {get;set;}
    public int Contact {get;set;}=-1000;
    public int[] Timers {get;set;}=new int[(int)Slot.Basic+1];
    public int[] Services {get;set;}=new int[3];
    public int Blessing {get;set;}
    public int BrewUntil {get;set;}
    public bool Surefoot {get;set;}
    public List<Loadout> Pages {get;set;}=[];
    public int VeilUntil {get;set;}
    public int Sharpened {get;set;}
    public Loadout Build {get;set;}=new(0,0,0,0,1);
    public Loadout Versus {get;set;}=Loadout.Template(0);
    public int Learned {get;set;}
    public int WorldSkills {get;set;}=1;
    public HashSet<Stone> Visited {get;set;}=[Stone.Town];
    public Dictionary<Kind,RecordBook> Bestiary {get;set;}=[];
    public HashSet<string> Memories {get;set;}=[];
    public Dictionary<string,int> Records {get;set;}=[];
    public List<V> Pins {get;set;}=[];
    public string Guild {get;set;}="";
    public int Streak {get;set;}
    public int StreakStart {get;set;}
    public int StarBegin {get;set;}
    public int Constellation {get;set;}
    public Feat Title {get;set;}
    public int Dye {get;set;}
    public int Form {get;set;}
    [JsonIgnore] public int Level=>Progress.Rank(Experience);
    [JsonIgnore] public int Budget=>Level-1;
    // A class with a sheet grows by base and job level. The eight world ranks
    // still open services and roads for everybody.
    [JsonIgnore] public bool Sheeted=>Catalog.Sheeted(Kind);
    [JsonIgnore] public int BaseLevel=>Sheet.Base(Experience);
    [JsonIgnore] public int JobLevel=>Sheet.Job(Experience);
    public bool Fits(Loadout kit)=>Sheeted?Sheet.Belongs(kit,Kind) && Sheet.Valid(kit,BaseLevel,JobLevel):!kit.Sheet && kit.Valid(Budget);
    // First day of a class with a sheet.
    public void OpenSheet()
    {
        if(!Sheeted)return;
        Build=Sheet.Novice(Kind);Versus=Sheet.Veteran(Kind);Learned=63;
    }
}
public static class Progress
{
    public static ReadOnlySpan<int> Steps=>[0,30,85,155,250,375,525,720];
    public static int Cap(Kind kind)=>Catalog.Sheeted(kind)?Sheet.XpCap:Steps[^1];
    public static int Rank(int xp)
    {
        for(int i=Steps.Length-1;i>0;i--)if(xp>=Steps[i])return i+1;
        return 1;
    }
}
public sealed class History
{
    public int Tick {get;set;}
    public long NextId {get;set;}=1;
    public Dictionary<string,Character> Heroes {get;set;}=[];
    public List<Chronicle> Stories {get;set;}=[];
    public string Banner {get;set;}="";
    [JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingDefault)] public int BellTick {get;set;}
    public string Defenders {get;set;}="";
    public Dictionary<string,long> Guilds {get;set;}=[];
    public long ActiveMatch {get;set;}
    public MatchReport? Report {get;set;}
    public MatchReport? LastSiege {get;set;}
    [JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingNull)] public Waterworks? Water {get;set;}
    public CloudSong? Song {get;set;}
    public long Id()=>NextId++;
    public void Add(long id,string title,string text)
    {
        Stories.Add(new(id,Tick,title,text));
        if(Stories.Count>180)Stories.RemoveRange(0,Stories.Count-180);
    }
}
public readonly record struct Journal(long Id,string Category,long Actor,int Time);

// One writer. A committed transition and its new world state are in the same SQLite
// transaction. Uncommitted network replies are never sent. No NuGet service required.
public sealed class Archive : IDisposable
{
    internal static readonly JsonSerializerOptions Json=new(){IncludeFields=true};
    const int Row=100,Done=101;
    const string Library="libsqlite3.so.0";
    const int Version=2;
    [DllImport(Library)]static extern int sqlite3_open_v2([MarshalAs(UnmanagedType.LPUTF8Str)]string path,out nint db,int flags,nint vfs);
    [DllImport(Library)]static extern nint sqlite3_errmsg(nint db);
    [DllImport(Library)]static extern int sqlite3_close_v2(nint db);
    [DllImport(Library)]static extern int sqlite3_exec(nint db,[MarshalAs(UnmanagedType.LPUTF8Str)]string sql,nint cb,nint data,nint err);
    [DllImport(Library)]static extern int sqlite3_prepare_v2(nint db,[MarshalAs(UnmanagedType.LPUTF8Str)]string sql,int size,out nint stmt,nint rest);
    [DllImport(Library)]static extern int sqlite3_finalize(nint stmt);
    [DllImport(Library)]static extern int sqlite3_bind_text(nint stmt,int n,[MarshalAs(UnmanagedType.LPUTF8Str)]string value,int bytes,nint free);
    [DllImport(Library)]static extern int sqlite3_step(nint stmt);
    [DllImport(Library)]static extern nint sqlite3_column_text(nint stmt,int n);
    nint handle;
    readonly FileStream? ownership;
    // Only the simulation thread touches the queue. SQLite has exactly
    // one writer. While it waits for disk, replace the next world image
    // but keep all its journal entries, in order, in the same transaction.
    sealed class Batch
    {
        public string Body="";
        public readonly List<Journal> Log=[];
        public Action? Hook;
    }
    const int MaxQueuedEvents=512;
    Task? pending;
    Batch? next;
    internal bool Writing=>pending!=null;
    internal int WaitingEvents=>next?.Log.Count??0;
    Batch? Join()
    {
        var job=pending;pending=null;
        var ready=next;next=null;
        // A failed transaction invalidates its successor. Do not write
        // a later image without the earlier journal entries on disposal.
        job?.GetAwaiter().GetResult();
        return ready;
    }
    void Start(Batch ready)=>pending=Task.Run(()=>Write(ready.Body,ready.Log,ready.Hook));
    internal void Poll()
    {
        if(pending?.IsCompleted==true && Join() is {} ready)Start(ready);
    }
    void Flush()
    {
        if(Join() is {} ready)Write(ready.Body,ready.Log,ready.Hook);
    }
    internal void Travel(History data,IReadOnlyList<Journal> changes,Action? beforeCommit=null)
    {
        ObjectDisposedException.ThrowIf(handle==0,this);
        Poll();
        if(WaitingEvents+changes.Count>MaxQueuedEvents)
        {
            // Bounded back pressure. Do not silently drop journal entries.
            Save(data,changes,beforeCommit);
            return;
        }
        var body=JsonSerializer.Serialize(data,Json);
        var ready=next??new Batch();
        ready.Body=body;
        ready.Log.AddRange(changes);
        ready.Hook+=beforeCommit;
        if(pending==null)Start(ready);else next=ready;
    }
    internal bool Checkpoint(History data,Action? beforeCommit=null)
    {
        Poll();
        if(pending!=null)return false;
        ObjectDisposedException.ThrowIf(handle==0,this);
        var body=JsonSerializer.Serialize(data,Json);
        pending=Task.Run(()=>Write(body,null,beforeCommit));
        return true;
    }
    string? Inspect(string sql,params string[] values)
    {
        Flush();
        return Query(sql,values);
    }
    public int Schema=>int.Parse(Inspect("PRAGMA user_version")!);
    public int Count=>int.Parse(Inspect("SELECT count(*) FROM journal")!);
    internal string? Entry(long id)=>Inspect("SELECT category FROM journal WHERE id=?1",id.ToString());
    public string Integrity=>Inspect("PRAGMA integrity_check")!;

    // The title screen can inspect an existing world while a local server
    // owns the writer lock. Preview never creates, migrates or saves it.
    public static History Preview(string path)
    {
        if(!File.Exists(path))return new();
        using var store=new Archive(path,true);
        return store.Read();
    }
    public Archive(string path):this(path,false){}
    Archive(string path,bool preview)
    {
        if(preview)
        {
            try
            {
                Check(sqlite3_open_v2(Path.GetFullPath(path),out handle,1|0x10000,0));
                if(Schema is <1 or >Version)throw new InvalidDataException("Unbekannte Spielstandversion");
                return;
            }
            catch{Dispose();throw;}
        }
        if(path!=":memory:")
        {
            path=Path.GetFullPath(path);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            ownership=new FileStream(path+".owner",FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None);
        }
        try
        {
            Check(sqlite3_open_v2(path,out handle,2|4|0x10000,0));
            int version=Schema;
            if(version>Version)throw new InvalidDataException($"Save schema {version} newer than {Version}");
            Exec("PRAGMA busy_timeout=3000; PRAGMA journal_mode=WAL; PRAGMA synchronous=FULL;");
            if(version==0)Exec("""
                BEGIN IMMEDIATE;
                CREATE TABLE world (slot INTEGER PRIMARY KEY CHECK(slot=1), body TEXT NOT NULL);
                PRAGMA user_version=1;
                COMMIT;
                """);
            if(version<2)Exec("""
                BEGIN IMMEDIATE;
                CREATE TABLE journal (id INTEGER PRIMARY KEY, category TEXT NOT NULL, actor INTEGER NOT NULL, tick INTEGER NOT NULL);
                ALTER TABLE world ADD COLUMN revision INTEGER NOT NULL DEFAULT 0;
                PRAGMA user_version=2;
                COMMIT;
                """);
            if(Integrity!="ok")throw new InvalidDataException("SQLite integrity check failed");
        }
        catch{Dispose();throw;}
    }
    void Check(int result)
    {
        if(result==0)return;
        string why=$"SQLite {result}: {Marshal.PtrToStringUTF8(sqlite3_errmsg(handle))}";
        // CORRUPT or NOTADB. Retrying a busy lock cannot repair these files.
        if((result&255) is 11 or 26)throw new InvalidDataException(why);
        throw new IOException(why);
    }
    internal void Exec(string sql)=>Check(sqlite3_exec(handle,sql,0,0,0));
    string? Query(string sql,params string[] values)
    {
        ObjectDisposedException.ThrowIf(handle==0,this);
        Check(sqlite3_prepare_v2(handle,sql,-1,out var statement,0));
        try
        {
            for(int i=0;i<values.Length;i++)
                Check(sqlite3_bind_text(statement,i+1,values[i],-1,-1));
            int result=sqlite3_step(statement);
            if(result==Row)return Marshal.PtrToStringUTF8(sqlite3_column_text(statement,0));
            if(result!=Done)Check(result);
            return null;
        }
        finally{sqlite3_finalize(statement);}
    }
    public History Read()
    {
        string? text=Inspect("SELECT body FROM world WHERE slot=1");
        if(text==null)return new();
        var result=JsonSerializer.Deserialize<History>(text,Json)??throw new InvalidDataException("Missing world state");
        if(result.Heroes==null || result.Stories==null || result.Guilds==null)
            throw new InvalidDataException("Missing world records");
        foreach(var c in result.Heroes.Values)
            if(c==null || !Catalog.Playable(c.Kind) || !c.Fits(c.Build) || !c.Versus.Valid() ||
                c.Timers is not {Length:(int)Slot.Basic+1} || c.Services is not {Length:3} || !Enum.IsDefined(c.Home) ||
                c.Visited==null || c.Pages==null || c.Bestiary==null || c.Memories==null || c.Records==null ||
                c.Bag==null || !c.Bag.Valid() || c.Pins==null || c.Name==null || c.Guild==null
                || !float.IsFinite(c.Position.X) || !float.IsFinite(c.Position.Y))
                throw new InvalidDataException($"Invalid saved character {c?.Id}");
        return result;
    }

    public void Save(History data,IReadOnlyList<Journal>? changes=null,Action? beforeCommit=null)
    {
        Flush();
        ObjectDisposedException.ThrowIf(handle==0,this);
        Write(JsonSerializer.Serialize(data,Json),changes,beforeCommit);
    }
    void Write(string encoded,IReadOnlyList<Journal>? changes,Action? beforeCommit)
    {
        Exec("BEGIN IMMEDIATE");
        try
        {
            if(changes!=null)foreach(var e in changes)Query(
                "INSERT INTO journal(id,category,actor,tick) VALUES(?1,?2,?3,?4)",
                e.Id.ToString(),e.Category,e.Actor.ToString(),e.Time.ToString());
            Query("""
                INSERT INTO world(slot,body,revision) VALUES(1,?1,1)
                ON CONFLICT(slot) DO UPDATE SET body=excluded.body, revision=world.revision+1
                """,encoded);
            beforeCommit?.Invoke();
            Exec("COMMIT");
        }
        catch{sqlite3_exec(handle,"ROLLBACK",0,0,0);throw;}
    }
    public void Backup(string path)
    {
        if(File.Exists(path))throw new IOException("Backup path already exists");
        Inspect("VACUUM INTO ?1",Path.GetFullPath(path));
    }
    public void Dispose()
    {
        try{Flush();}
        finally
        {
            if(handle!=0)sqlite3_close_v2(handle);
            handle=0;
            ownership?.Dispose();
        }
    }
}
