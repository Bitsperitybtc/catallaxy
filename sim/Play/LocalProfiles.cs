#nullable enable
using System;
using System.IO;
using System.Text;
using System.Runtime.InteropServices;
using System.Text.Json;

namespace Catallaxy.World;

public record JourneyRow(string Name,Kind Kind,int Level,int Experience,Region Area,Stone Home,int Places,int Creatures,
    int Victories,string Guild);

public sealed class LocalProfiles
{
    // File.Move can race between the destination check and rename on Unix.
    // link(2) publishes the complete file or leaves an existing name intact.
    [DllImport("libc",EntryPoint="link",SetLastError=true)]
    static extern int Publish([MarshalAs(UnmanagedType.LPUTF8Str)]string temp,
        [MarshalAs(UnmanagedType.LPUTF8Str)]string final);
    readonly string folder;
    public LocalProfiles(string userFolder)=>folder=Path.Combine(userFolder,"profiles");

    public string FileFor(string profile,Kind kind)
    {
        if(!Catalog.Playable(kind))throw new ArgumentOutOfRangeException(nameof(kind));
        string id=Realm.Clean(profile,26);
        if(id.Length==0)throw new InvalidDataException("Profilname fehlt");
        return Path.Combine(folder,$"{id}-{kind}.txt");
    }

    static string ReadTicket(string path)
    {
        if(new FileInfo(path).Length>128)throw new InvalidDataException("Profildatei ist ungültig");
        string ticket=File.ReadAllText(path).Trim();
        if(!Guid.TryParseExact(ticket,"N",out _))throw new InvalidDataException("Profildatei ist ungültig");
        return ticket;
    }

    // Only the explicit start of an adventure may allocate a local identity.
    // Two windows opening the same empty slot must choose the same ticket.
    public string Open(string profile,Kind kind)
    {
        string path=FileFor(profile,kind);
        if(File.Exists(path))return ReadTicket(path);
        Directory.CreateDirectory(folder);
        string ticket=Guid.NewGuid().ToString("N");
        string temp=Path.Combine(folder,$"profile-{Guid.NewGuid():N}.tmp");
        bool ours=false;
        try
        {
            using(var stream=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None))
            {
                ours=true;
                stream.Write(Encoding.ASCII.GetBytes(ticket));
                stream.Flush(true);
            }
            if(Publish(temp,path)==0)return ticket;
            int error=Marshal.GetLastPInvokeError();
            if(File.Exists(path))return ReadTicket(path);
            throw new IOException($"Profil konnte nicht angelegt werden (Linux {error})");
        }
        finally{if(ours)File.Delete(temp);}
    }

    public JourneyRow? Describe(History history,string profile,Kind kind)
    {
        string path=FileFor(profile,kind);
        if(!File.Exists(path) || !history.Heroes.TryGetValue(ReadTicket(path),out var c))return null;
        if(c.Kind!=kind)throw new InvalidDataException("Klasse passt nicht zum Profil");
        return new(c.Name,c.Kind,c.Level,c.Experience,Province.Zone(c.Position),c.Home,
            c.Visited.Count,c.Bestiary.Count,c.Records.Count,c.Guild);
    }
    public static bool Failed(Exception error)=>error is IOException or InvalidDataException or
        UnauthorizedAccessException or JsonException or DllNotFoundException or NotSupportedException;
}
