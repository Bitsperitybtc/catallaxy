#nullable enable
using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text.Json;
using System.Threading;
using System.Threading.Channels;
using System.Threading.Tasks;
using System.Diagnostics;

namespace Catallaxy.World;

// Framed, bounded loopback transport. Readers and writers never advance the
// simulation. An unresponsive UI cannot stall the other clients' world tick.
internal sealed class Link : IDisposable
{
    readonly TcpClient socket;
    readonly NetworkStream stream;
    readonly Channel<byte[]> inbound,outbound;
    readonly int maximum;
    int disposed;
    public volatile string? Error;
    public bool Closed=>disposed!=0;
    public int Queued=>inbound.Reader.Count;
    public int Pending=>outbound.Reader.Count;
    public Link(TcpClient socket,bool server)
    {
        this.socket=socket;
        maximum=server?1024:Wire.MaxFrame;
        int backlog=server?180:60;
        // A client consumes full snapshots. Keep the latest during loading
        // stalls. Ordered player commands on the server must never be dropped.
        inbound=Channel.CreateBounded<byte[]>(new BoundedChannelOptions(backlog) {
            FullMode=server?BoundedChannelFullMode.Wait:BoundedChannelFullMode.DropOldest
        });
        outbound=Channel.CreateBounded<byte[]>(server?60:180);
        socket.NoDelay=true;
        stream=socket.GetStream();
        _=Receive();
        _=Send();
    }
    public bool Read(out byte[] data)=>inbound.Reader.TryRead(out data!);
    public bool Queue(byte[] primary,byte[]? extra=null)
    {
        int n=primary.Length+(extra?.Length??0);
        if(Closed || n<=0 || n>Wire.MaxFrame)return false;
        byte[] frame=GC.AllocateUninitializedArray<byte>(4+n);
        BinaryPrimitives.WriteInt32LittleEndian(frame,n);
        primary.CopyTo(frame,4);
        extra?.CopyTo(frame,4+primary.Length);
        if(outbound.Writer.TryWrite(frame))return true;
        Error="Zu viele ausstehende Nachrichten";Dispose();return false;
    }
    async Task Receive()
    {
        var header=new byte[4];
        try
        {
            while(!Closed)
            {
                await stream.ReadExactlyAsync(header).ConfigureAwait(false);
                int n=BinaryPrimitives.ReadInt32LittleEndian(header);
                if(n<1 || n>maximum)throw new InvalidDataException("Ungültige Paketlänge");
                var packet=GC.AllocateUninitializedArray<byte>(n);
                await stream.ReadExactlyAsync(packet).ConfigureAwait(false);
                if(!inbound.Writer.TryWrite(packet))throw new IOException("Überlasteter Empfänger");
            }
        }
        catch(Exception ex) when(ex is IOException or ObjectDisposedException or InvalidDataException or SocketException)
        { if(!Closed)Error=ex.Message; }
        finally { Dispose(); }
    }
    async Task Send()
    {
        try
        {
            await foreach(var item in outbound.Reader.ReadAllAsync().ConfigureAwait(false))
                await stream.WriteAsync(item).ConfigureAwait(false);
        }
        catch(Exception ex) when(ex is IOException or ObjectDisposedException or SocketException)
        { if(!Closed)Error=ex.Message; }
        finally{Dispose();}
    }
    public void Dispose()
    {
        if(Interlocked.Exchange(ref disposed,1)!=0)return;
        outbound.Writer.TryComplete();inbound.Writer.TryComplete();
        socket.Dispose();
    }
}

// Optional deterministic impairment of the application messages, on top of TCP.
// Loss affects expendable movement updates and snapshots. Commands with a side
// effect incur retransmission delay instead of silently vanishing.
public sealed class Conditions(int seed,int halfTripMs=50,int jitterMs=10,int dropPercent=1)
{
    readonly Random dice=new(seed);
    public int Dropped {get;private set;}
    public int Retried {get;private set;}
    public int Sent {get;private set;}
    public long Delay(bool reliable)
    {
        Sent++;
        int delay=halfTripMs+dice.Next(-jitterMs,jitterMs+1);
        if(dice.Next(100)<dropPercent)
        {
            if(!reliable){Dropped++;return -1;}
            Retried++;delay+=2*halfTripMs;
        }
        return Stopwatch.GetTimestamp()+delay*Stopwatch.Frequency/1000;
    }
}

public sealed class Client : IDisposable
{
    readonly Link link;
    readonly Conditions? conditions;
    readonly Queue<(long At,byte[] Data)> toServer=[],fromServer=[];
    readonly Notices notices=new();
    public Snapshot? Latest {get;private set;}
    public bool Closed=>link.Closed;
    public string? Error=>link.Error;
    public int Packets {get;private set;}
    public long Bytes {get;private set;}
    public int Lag=>link.Queued+link.Pending+toServer.Count+fromServer.Count;
    public Client(int port,Login login,Conditions? conditions=null)
    {
        this.conditions=conditions;
        var socket=new TcpClient(AddressFamily.InterNetwork);
        try{socket.Connect(IPAddress.Loopback,port);}
        catch{socket.Dispose();throw;}
        link=new(socket,false);link.Queue(Wire.Encode(login));
    }

    public void Push(Message cmd)
    {
        var data=Wire.Submit(cmd,Latest?.Arena??0);
        if(conditions==null){link.Queue(data);return;}
        long time=conditions.Delay(cmd.Request.Verb!=Verb.None || cmd.Command.Ordered);
        if(time!=-1)toServer.Enqueue((time,data));
        Drain();
    }
    void Drain()
    {
        long time=Stopwatch.GetTimestamp();
        while(toServer.TryPeek(out var item) && item.At<=time)link.Queue(toServer.Dequeue().Data);
    }

    public bool Pump(bool decode=true)
    {
        Drain();
        byte[]? frame=null;
        while(link.Read(out var msg))
        {
            Bytes+=msg.Length+4;Packets++;
            if(conditions==null)frame=msg;
            else
            {
                long time=conditions.Delay(false);
                if(time!=-1)fromServer.Enqueue((time,msg));
            }
        }
        while(fromServer.TryPeek(out var item) && item.At<=Stopwatch.GetTimestamp())frame=fromServer.Dequeue().Data;
        if(frame==null)return false;
        if(decode)Latest=notices.Receive(Wire.Read(frame));
        return true;
    }
    public void Dispose()=>link.Dispose();
}

public sealed class Host : IDisposable
{
    sealed class Conn(Link link,int now)
    {
        public readonly Link Link=link;
        public Player? Player;
        public readonly int Began=now;
        public Order Repeat;
        public long Arena;
        public int Last;
    }
    public readonly Realm World;
    readonly TcpListener listener;
    readonly List<Conn> connections=[];
    readonly List<Flash> events=[];
    public int Port=>((IPEndPoint)listener.LocalEndpoint).Port;
    public long WorldTicks {get;private set;}
    public int InputPeak {get;private set;}
    public int OutputPeak {get;private set;}
    public int MaxBacklog {get;private set;}
    public int MaxOutput {get;private set;}
    public int Depth {get;private set;}
    public int Broadcasts {get;private set;}
    public int Rejected {get;private set;}
    readonly bool quick;
    public int SendInterval=>quick && connections.Count<=8 && OutputPeak<4?1:Wire.Interval;
    public Host(Realm world,int port,bool quick=true)
    {
        World=world;this.quick=quick;
        listener=new(IPAddress.Loopback,port);
        listener.Start(48);
    }
    public void Step()
    {
        while(listener.Pending())
        {
            var sock=listener.AcceptTcpClient();
            if(connections.Count>=48){sock.Dispose();continue;}
            connections.Add(new(new(sock,true),World.Time));
        }
        Depth=InputPeak=OutputPeak=0;
        for(int i=connections.Count-1;i>=0;i--)
        {
            var conn=connections[i];var link=conn.Link;
            if(link.Closed || (conn.Player==null && World.Time-conn.Began>300))
            {
                if(conn.Player!=null)World.Leave(conn.Player);
                link.Dispose();connections.RemoveAt(i);continue;
            }
            try
            {
                int queued=link.Queued,pending=link.Pending;
                InputPeak=Math.Max(InputPeak,queued);
                OutputPeak=Math.Max(OutputPeak,pending);
                MaxBacklog=Math.Max(MaxBacklog,queued);
                MaxOutput=Math.Max(MaxOutput,pending);
                Depth+=queued+pending;
                if(conn.Player==null && link.Read(out var hello))
                {
                    var login=Wire.Decode<Login>(hello);
                    if(login.Version!=Wire.Version || login.Name==null)throw new InvalidDataException("Login");
                    conn.Player=World.Enter(login.Ticket,login.Name,login.Kind);
                }
                if(conn.Player is not Player p)continue;
                long arena=p.InBattle?World.Match!.Id:0;
                Message? selected=null;
                // Coalesce stale motion; cast and confirmation edges stay ordered.
                while(link.Read(out var frame))
                {
                    var msg=Wire.ReadOrder(frame,out long origin);
                    if(msg.Command.Number<=p.Ack || selected.HasValue && msg.Command.Number<=selected.Value.Command.Number)continue;
                    // A client cannot know the result until the next snapshot.
                    // Acknowledge its old command without taking that last
                    // sword swing, key press or step into the village.
                    if(origin!=arena)
                    {
                        selected=new Message(new(default,default,Number:msg.Command.Number));
                        continue;
                    }
                    selected=msg;
                    if(msg.Command.Ordered || msg.Request.Verb!=Verb.None)break;
                }
                if(selected is Message request)
                {
                    World.Submit(p,request);
                    conn.Repeat=request.Command with {Cast=Slot.None,Charge=0,Edge=InputEdge.None};
                    conn.Last=World.Time;conn.Arena=arena;
                }
                else if(conn.Arena==arena && World.Time-conn.Last<=6)p.Body.Input=conn.Repeat;
            }
            catch(Exception ex) when(ex is ArgumentException or IOException or InvalidOperationException or InvalidDataException or JsonException or FormatException)
            {
                Rejected++;link.Dispose();
            }
        }
        long begin=Stopwatch.GetTimestamp();
        World.Step();
        WorldTicks=Stopwatch.GetTimestamp()-begin;
        // A consumer is allowed to skip stale pictures, even when several
        // arrive during a single render. Keep a short overlap of notices so
        // that taps, impacts and parries survive that same coalescing.
        int expired=World.Time-Wire.FlashTicks;
        int skip=0;
        while(skip<events.Count && events[skip].Tick<=expired)skip++;
        if(skip!=0)events.RemoveRange(0,skip);
        events.AddRange(World.Sim.Events);
        if(World.Time%SendInterval!=0)return;
        if(connections.Count>0)
        {
            byte[] shared=Wire.Public(World,events);
            foreach(var conn in connections)
                if(conn.Player is Player p && !conn.Link.Closed)conn.Link.Queue(shared,Wire.Private(p));
            Broadcasts++;
        }
    }
    public void Dispose()
    {
        listener.Stop();
        foreach(var c in connections)
        {
            c.Link.Dispose();
            if(c.Player!=null)World.Leave(c.Player);
        }
        connections.Clear();
        World.Save();
    }
}
