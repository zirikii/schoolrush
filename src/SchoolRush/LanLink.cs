using System.Net;
using System.Net.Sockets;
using System.Text;
using SchoolRush.Core;

namespace SchoolRush;

/// <summary>
/// LAN host/join using a 4-letter room code.
/// Host listens on TCP 24765 and broadcasts UDP beacons on 24766: SRUSH|CODE|PORT.
/// Guest listens for the matching beacon, then opens a TCP connection.
/// Messages are newline-delimited JSON.
/// </summary>
public sealed class LanLink : IDisposable
{
    private readonly bool _host;
    private readonly string _code;
    private TcpListener? _listener;
    private TcpClient? _client;
    private UdpClient? _udp;
    private NetworkStream? _stream;
    private readonly StringBuilder _inbox = new();
    private readonly Queue<NetMessage> _messages = new();
    private CancellationTokenSource? _cts;
    public bool Connected { get; private set; }
    public string Status { get; private set; } = "Idle";

    public LanLink(bool host, string code)
    {
        _host = host;
        _code = code;
    }

    public void Start()
    {
        _cts = new CancellationTokenSource();
        if (_host) _ = Task.Run(() => HostLoop(_cts.Token));
        else _ = Task.Run(() => GuestLoop(_cts.Token));
    }

    public void Send(NetMessage message)
    {
        if (_stream == null || !Connected) return;
        try
        {
            var line = Protocol.Encode(message) + "\n";
            var bytes = Encoding.UTF8.GetBytes(line);
            _stream.Write(bytes, 0, bytes.Length);
        }
        catch (IOException)
        {
            Connected = false;
            Status = "Disconnected";
        }
    }

    public List<NetMessage> Drain()
    {
        var list = new List<NetMessage>();
        lock (_messages)
        {
            while (_messages.Count > 0) list.Add(_messages.Dequeue());
        }
        return list;
    }

    private async Task HostLoop(CancellationToken token)
    {
        try
        {
            _listener = new TcpListener(IPAddress.Any, Protocol.DefaultGamePort);
            _listener.Start();
            _udp = new UdpClient { EnableBroadcast = true };
            Status = $"Hosting {_code}";
            var beacon = Encoding.UTF8.GetBytes($"SRUSH|{_code}|{Protocol.DefaultGamePort}");
            var accept = _listener.AcceptTcpClientAsync(token).AsTask();
            while (!token.IsCancellationRequested && !accept.IsCompleted)
            {
                try { await _udp.SendAsync(beacon, beacon.Length, new IPEndPoint(IPAddress.Broadcast, Protocol.DiscoveryPort)); }
                catch (SocketException) { /* LAN broadcast may be blocked; join by localhost still works */ }
                await Task.Delay(400, token);
            }
            _client = await accept;
            Attach(_client);
            Status = "Partner connected";
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            Status = "Host error: " + ex.Message;
        }
    }

    private async Task GuestLoop(CancellationToken token)
    {
        try
        {
            Status = $"Looking for {_code}";
            _udp = new UdpClient(Protocol.DiscoveryPort) { EnableBroadcast = true };
            IPEndPoint? host = null;
            var deadline = DateTime.UtcNow.AddSeconds(12);
            while (!token.IsCancellationRequested && DateTime.UtcNow < deadline && host == null)
            {
                if (_udp.Available > 0)
                {
                    var result = await _udp.ReceiveAsync(token);
                    var text = Encoding.UTF8.GetString(result.Buffer);
                    var parts = text.Split('|');
                    if (parts.Length == 3 && parts[0] == "SRUSH" && parts[1] == _code && int.TryParse(parts[2], out var port))
                    {
                        host = new IPEndPoint(result.RemoteEndPoint.Address, port);
                    }
                }
                else
                {
                    await Task.Delay(80, token);
                }
            }

            _client = new TcpClient();
            if (host != null)
            {
                await _client.ConnectAsync(host.Address, host.Port, token);
            }
            else
            {
                // Same-machine fallback when UDP broadcast is unavailable.
                await _client.ConnectAsync(IPAddress.Loopback, Protocol.DefaultGamePort, token);
            }
            Attach(_client);
            Status = "Connected";
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            Status = "Join failed: " + ex.Message;
        }
    }

    private void Attach(TcpClient client)
    {
        _stream = client.GetStream();
        Connected = true;
        _ = Task.Run(ReadLoop);
    }

    private async Task ReadLoop()
    {
        var buffer = new byte[8192];
        try
        {
            while (_stream != null)
            {
                var read = await _stream.ReadAsync(buffer);
                if (read <= 0) break;
                _inbox.Append(Encoding.UTF8.GetString(buffer, 0, read));
                while (true)
                {
                    var text = _inbox.ToString();
                    var nl = text.IndexOf('\n');
                    if (nl < 0) break;
                    var line = text[..nl];
                    _inbox.Remove(0, nl + 1);
                    var msg = Protocol.Decode(line);
                    if (msg != null)
                    {
                        lock (_messages) _messages.Enqueue(msg);
                    }
                }
            }
        }
        catch (IOException)
        {
            // peer closed
        }
        Connected = false;
        Status = "Disconnected";
    }

    public void Dispose()
    {
        _cts?.Cancel();
        _stream?.Dispose();
        _client?.Dispose();
        _listener?.Stop();
        _udp?.Dispose();
        _cts?.Dispose();
    }
}
