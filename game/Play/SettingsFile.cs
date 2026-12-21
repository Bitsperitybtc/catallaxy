#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading;
using Catallaxy.World;
namespace Catallaxy.Play;

// These are local input preferences. Never place data about the world, a
// login ticket or the identity of another player in this file.
internal sealed partial class Preferences
{
    const int CurrentSchema=1;
    public int SettingsVersion {get;set;}=CurrentSchema;
    public Kind Recent {get;set;}
    public int LastProfile {get;set;}
    public bool TravelAlone {get;set;}
    public Profile Profile {get;set;}
    public Layout Variant {get;set;}
    public bool Preview {get;set;}
    public bool Quiet {get;set;}
    public bool SilentChoir {get;set;}
    public bool NoChat {get;set;}
    public bool Reduced {get;set;}
    public int Quality {get;set;}=1;
    public bool NoShake {get;set;}
    public bool Symbols {get;set;}=true;
    public float Sound {get;set;}=.7f;
    public float Music {get;set;}=.42f;
    public float Ambience {get;set;}=.65f;
    public int CursorPixels {get;set;}
    public float Scale {get;set;}=1;
    public float Interface {get;set;}=1;
    public Dictionary<Kind,Loadout> Custom {get;set;}=[];
    public Dictionary<string,Dictionary<Button,Binding>> Mappings {get;set;}=[];
    [System.Text.Json.Serialization.JsonExtensionData]
    public Dictionary<string,JsonElement>? Extra {get;set;}

    string Current=>$"{Profile}-{Variant}";
    internal string Warning="",Detail="";
    internal string? FileName;
    Func<string,bool>? available;
    Func<Binding,string>? localize;
    JsonObject? original;
    bool readOnly;
    static readonly object gate=new();

    internal Keymap Map()
    {
        var map=new Keymap(Profile,Variant){Localize=localize};
        if(Mappings.TryGetValue(Current,out var keys))map.Restore(keys,available);
        return map;
    }

    internal bool Set(Keymap map)
    {
        Profile=map.Profile;Variant=map.Variant;Mappings[Current]=new(map.Keys);
        return Save();
    }

    internal static string Name(string folder,string profile)
    {
        string id=Realm.Clean(profile,26);
        return id=="Profil"?Path.Combine(folder,"input.json"):
            Path.Combine(folder,"profiles",$"input-{id}.json");
    }
    static bool Failed(Exception e)=>e is IOException or UnauthorizedAccessException or JsonException or
        NotSupportedException or InvalidDataException;
    static bool Volume(float v)=>float.IsFinite(v) && v>=0 && v<=1;
    bool Valid(Func<string,bool>? supported)
    {
        if(!Enum.IsDefined(Profile) || !Enum.IsDefined(Variant) || !Catalog.Playable(Recent) ||
            LastProfile is <0 or >3 || !Volume(Sound) || !Volume(Music) || !Volume(Ambience) ||
            !(Scale>=.7f && Scale<=1.4f && Interface>=.85f && Interface<=1.15f) ||
            CursorPixels is not (0 or 38 or 48 or 60 or 74) || Quality is <0 or >2 || SettingsVersion!=CurrentSchema ||
            Custom==null || Mappings==null || Mappings.Count>6)return false;
        foreach(var (kind,build) in Custom)
            if(!Catalog.Playable(kind) || !build.Valid())return false;
        foreach(var (name,keys) in Mappings)
        {
            string[] mode=name.Split('-');
            if(mode.Length!=2 || !Enum.TryParse<Profile>(mode[0],out var profile) || !Enum.IsDefined(profile) ||
                !Enum.TryParse<Layout>(mode[1],out var variant) || !Enum.IsDefined(variant) ||
                name!=$"{profile}-{variant}" || !new Keymap(profile,variant).Restore(keys,supported))return false;
        }
        return true;
    }

    static byte[]? Content(string path)
    {
        try
        {
            using var f=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read|FileShare.Delete);
            if(f.Length>262144)throw new IOException("settings too large");
            var buffer=new byte[f.Length];
            f.ReadExactly(buffer);
            return buffer;
        }
        catch(FileNotFoundException){return null;}
        catch(DirectoryNotFoundException){return null;}
    }
    static Preferences? Decode(byte[]? raw,Func<string,bool>? supported)
    {
        if(raw==null)return new();
        try
        {
            var values=JsonSerializer.Deserialize<Preferences>(raw);
            if(values?.SettingsVersion>CurrentSchema)throw new NotSupportedException("settings newer");
            return values!=null && values.Valid(supported)?values:null;
        }
        catch(JsonException){return null;}
    }

    internal static Preferences LoadAt(string folder,string profile,Func<string,bool>? supported=null,
        Func<Binding,string>? captions=null,bool write=true)
    {
        string path=Name(folder,profile);
        Preferences value;
        try
        {
            value=Decode(Content(path),supported)??new(){Warning="Einstellungen defekt. Beim Speichern wird das Original gesichert."};
        }
        catch(Exception ex) when(Failed(ex))
        {
            value=new(){readOnly=true,Warning=ex is NotSupportedException?
                "Einstellungen aus einer neueren Version. Änderungen gelten nur bis zum Beenden.":
                "Einstellungen nicht lesbar. Änderungen gelten nur bis zum Beenden."};
        }
        value.FileName=write?path:null;
        value.available=supported;value.localize=captions;
        value.original=value.Snapshot();
        return value;
    }

    JsonObject Snapshot()=>JsonSerializer.SerializeToNode(this)!.AsObject();

    // Two windows can be playing different characters. Write only this
    // window's edits on top of the latest settings. A key map is one unit,
    // otherwise two independent swaps could produce a duplicate binding.
    static void Patch(JsonObject current,JsonObject previous,JsonObject updated)
    {
        foreach(var (key,value) in updated)
        {
            if(JsonNode.DeepEquals(value,previous[key]))continue;
            if(key is nameof(Mappings) or nameof(Custom) && value is JsonObject dict)
            {
                var old=previous[key]?.AsObject();
                var latest=current[key]!.AsObject();
                foreach(var (k,item) in dict)
                    if(!JsonNode.DeepEquals(item,old?[k]))latest[k]=item?.DeepClone();
            }
            else current[key]=value?.DeepClone();
        }
    }

    static FileStream WriteLock(string path)
    {
        for(int i=0;;i++)
        {
            try{return new(path+".lock",FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None);}
            catch(IOException) when(i<20){Thread.Sleep(5);}
        }
    }

    internal bool Save()
    {
        if(FileName==null)return true;
        if(readOnly)return false;
        try
        {
            if(!Valid(available))throw new InvalidDataException("settings invalid");
            var snapshot=Snapshot();
            if(JsonNode.DeepEquals(original,snapshot))return true;
            lock(gate)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(FileName)!);
                for(int attempt=0;;attempt++)
                {
                    if(attempt>24)throw new IOException("too many changes");
                    var before=Content(FileName);
                    var other=Decode(before,available);
                    bool broken=other==null;
                    var result=other?.Snapshot()??snapshot;
                    if(!broken)Patch(result,original!,snapshot);
                    if(result.Deserialize<Preferences>()?.Valid(available)!=true)
                        throw new InvalidDataException("merged settings invalid");
                    string tag=Guid.NewGuid().ToString("N");
                    string temp=FileName+"."+tag+".tmp";
                    bool created=false;
                    try
                    {
                        using(var file=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None))
                        {
                            created=true;
                            JsonSerializer.Serialize(file,result);
                            file.Flush(true);
                        }
                        // Reading, parsing, merging and flushing happen off
                        // the lock. Retry on the latest copy if a peer won.
                        using var hold=WriteLock(FileName);
                        var now=Content(FileName);
                        if((now==null)!=(before==null) || !now.AsSpan().SequenceEqual(before))continue;
                        if(broken)File.Copy(FileName,FileName+"."+tag+".defekt");
                        File.Move(temp,FileName,true);
                    }
                    finally{if(created)File.Delete(temp);}
                    original=snapshot;
                    Detail="";
                    Warning=broken?"Ungültige Einstellungen im selben Ordner als .defekt gesichert.":"";
                    break;
                }
            }
            return true;
        }
        catch(Exception ex) when(Failed(ex))
        {
            Detail=ex.Message;
            Warning="Einstellungen nicht gespeichert. Speicherort und Zugriffsrechte prüfen.";
            return false;
        }
    }
}
