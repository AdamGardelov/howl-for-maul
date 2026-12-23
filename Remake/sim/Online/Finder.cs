using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
namespace FrostMaze.Simulation.Online
{
    /// <summary>A match somebody hosts within reach. Everything but the address comes from the other computer, so it is only ever shown.</summary>
    public sealed class OpenGame
    {
        public string Address="",Host="",Map="";public int Port,Players,Badge;public bool Locked,InLobby,SameVersion;
        public bool Joinable=>InLobby&&SameVersion&&Players<4;
    }
    /// <summary>
    /// Looks for hosted matches so nobody has to type an address: every computer that Tailscale says is online is asked,
    /// and a short call goes out on the local network. Nothing is sent anywhere else.
    /// </summary>
    public sealed class Finder : IDisposable
    {
        public const int DefaultPort=47777;const int Wait=1500,Pause=3000;
        static readonly byte[] Call=Encoding.ASCII.GetBytes("howl-for-maul?"),Answer=Encoding.ASCII.GetBytes("howl-for-maul!");
        readonly int port;readonly Func<IEnumerable<string>> friends;readonly CancellationTokenSource stop=new CancellationTokenSource();
        volatile OpenGame[] games=Array.Empty<OpenGame>();volatile bool looked;volatile int online=-1;volatile string own="";
        public IReadOnlyList<OpenGame> Games=>games;
        /// <summary>True once every place has been asked at least once.</summary>
        public bool Looked=>looked;
        /// <summary>Friends' computers online on Tailscale, or -1 where Tailscale is missing or off.</summary>
        public int Online=>online;
        /// <summary>This computer's address on Tailscale, or nothing.</summary>
        public string Own=>own;
        public Finder(int port=DefaultPort,Func<IEnumerable<string>> friends=null)
        {
            this.port=port;this.friends=friends??Tailnet;new Thread(Search){IsBackground=true,Name="Howl finder"}.Start();
        }
        void Search()
        {
            while(!stop.IsCancellationRequested) {
                try {
                    var near=Task.Run(Nearby);var found=friends().Concat(near.Result).Distinct().Take(64).Select(a=>Task.Run(()=>Ask(a))).ToArray();Task.WaitAll(found);
                    // The same computer may answer on two networks; one line each is enough.
                    games=found.Select(t=>t.Result).Where(g=>g!=null).GroupBy(g=>g.Badge).Select(g=>g.First()).OrderByDescending(g=>g.Joinable).ThenBy(g=>g.Host,StringComparer.Ordinal).ToArray();
                } catch(Exception) { games=Array.Empty<OpenGame>(); }
                looked=true;if(stop.Token.WaitHandle.WaitOne(Pause))return;
            }
        }
        /// <summary>Every host greets a caller first, with who and what it is. Listen to that and hang up.</summary>
        OpenGame Ask(string address)
        {
            try {
                using(var socket=new TcpClient()) {
                    if(!socket.ConnectAsync(address,port).Wait(Wait))return null;
                    socket.ReceiveTimeout=Wait;using(var r=new BinaryReader(socket.GetStream())) {
                        int n=r.ReadInt32();if(n<=0||n>Protocol.MaxBytes)return null;var bytes=r.ReadBytes(n);if(bytes.Length<n)return null;var p=Protocol.Decode(bytes);if(p.Kind!=Kind.Challenge||p.Members.Length!=2)return null;
                        return new OpenGame{Address=address,Port=port,Host=Session.Clean(p.Members[0].Name),Map=Session.Clean(p.Members[1].Name),Badge=p.C,Players=Math.Max(1,Math.Min(4,p.B)),InLobby=p.A==(int)Stage.Lobby,Locked=p.Flag,SameVersion=p.Extra==Protocol.Version};
                    }
                }
            } catch(Exception) { return null; }
        }
        // ---- the local network
        IEnumerable<string> Nearby()
        {
            var heard=new HashSet<string>();
            try {
                using(var u=new UdpClient(new IPEndPoint(IPAddress.Any,0)){EnableBroadcast=true}) {
                    foreach(var to in Shores())try{u.Send(Call,Call.Length,new IPEndPoint(to,port));}catch(SocketException){}
                    var clock=Stopwatch.StartNew();
                    while(clock.ElapsedMilliseconds<700&&heard.Count<32) {
                        u.Client.ReceiveTimeout=(int)Math.Max(1,700-clock.ElapsedMilliseconds);var from=new IPEndPoint(IPAddress.Any,0);
                        if(u.Receive(ref from).AsSpan().SequenceEqual(Answer))heard.Add(from.Address.ToString());
                    }
                }
            } catch(SocketException) { }
            return heard;
        }
        /// <summary>The broadcast address of each network this computer is on.</summary>
        static IEnumerable<IPAddress> Shores()
        {
            var all=new HashSet<IPAddress>{IPAddress.Broadcast};
            foreach(var card in NetworkInterface.GetAllNetworkInterfaces())if(card.OperationalStatus==OperationalStatus.Up&&card.NetworkInterfaceType!=NetworkInterfaceType.Loopback)foreach(var a in card.GetIPProperties().UnicastAddresses) {
                if(a.Address.AddressFamily!=AddressFamily.InterNetwork||a.PrefixLength<8||a.PrefixLength>30)continue;
                var b=a.Address.GetAddressBytes();for(int bit=a.PrefixLength;bit<32;bit++)b[bit/8]|=(byte)(128>>(bit%8));all.Add(new IPAddress(b));
            }
            return all;
        }
        /// <summary>The host's side of the call: answers with a word no longer than the question.</summary>
        internal static UdpClient Beacon(int port)
        {
            UdpClient u=null;
            try {
                u=new UdpClient(new IPEndPoint(IPAddress.Any,port));var socket=u;
                new Thread(()=>{while(true){try{var from=new IPEndPoint(IPAddress.Any,0);if(socket.Receive(ref from).AsSpan().SequenceEqual(Call))socket.Send(Answer,Answer.Length,from);}catch(ObjectDisposedException){return;}catch(SocketException){if(socket.Client==null||!socket.Client.IsBound)return;Thread.Sleep(50);}catch(NullReferenceException){return;}}}){IsBackground=true,Name="Howl beacon"}.Start();return u;
            } catch(SocketException) { u?.Dispose();return null; }
        }
        // ---- Tailscale
        IEnumerable<string> Tailnet()
        {
            string text=Status();if(text==null){online=-1;own="";return Array.Empty<string>();}
            var (up,mine,peers)=Read(text);online=up?peers.Length:-1;own=up?mine:"";return up?peers:Array.Empty<string>();
        }
        /// <summary>Reads what "tailscale status --json" prints: is it on, our own address, and the address of everyone online.</summary>
        public static (bool Up,string Own,string[] Peers) Read(string json)
        {
            try {
                using(var d=JsonDocument.Parse(json)) {
                    var root=d.RootElement;if(!root.TryGetProperty("BackendState",out var state)||state.GetString()!="Running")return (false,"",Array.Empty<string>());
                    string First(JsonElement e){if(e.TryGetProperty("TailscaleIPs",out var ips)&&ips.ValueKind==JsonValueKind.Array)foreach(var ip in ips.EnumerateArray())if(IPAddress.TryParse(ip.GetString(),out var a)&&a.AddressFamily==AddressFamily.InterNetwork)return a.ToString();return "";}
                    var peers=new List<string>();if(root.TryGetProperty("Peer",out var all)&&all.ValueKind==JsonValueKind.Object)foreach(var p in all.EnumerateObject())if(p.Value.TryGetProperty("Online",out var on)&&on.ValueKind==JsonValueKind.True){string a=First(p.Value);if(a.Length>0)peers.Add(a);}
                    return (true,root.TryGetProperty("Self",out var self)?First(self):"",peers.ToArray());
                }
            } catch(Exception e) when(e is JsonException||e is InvalidOperationException) { return (false,"",Array.Empty<string>()); }
        }
        static string Status()
        {
            var places=new List<string>{"tailscale"};if(OperatingSystem.IsWindows())places.Insert(0,Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),"Tailscale","tailscale.exe"));else places.AddRange(new[]{"/usr/bin/tailscale","/usr/local/bin/tailscale"});
            foreach(var place in places) {
                if(Path.IsPathRooted(place)&&!File.Exists(place))continue;
                try {
                    using(var p=Process.Start(new ProcessStartInfo(place,"status --json"){RedirectStandardOutput=true,RedirectStandardError=true,UseShellExecute=false,CreateNoWindow=true})) {
                        p.ErrorDataReceived+=(_,__)=>{};p.BeginErrorReadLine();var text=p.StandardOutput.ReadToEndAsync();if(!text.Wait(3000)){p.Kill();return null;}
                        return text.Result;
                    }
                } catch(Exception) { }
            }
            return null;
        }
        public void Dispose(){stop.Cancel();}
    }
}
