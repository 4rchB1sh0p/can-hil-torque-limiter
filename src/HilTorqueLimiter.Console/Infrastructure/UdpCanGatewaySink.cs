using System.Net;
using System.Net.Sockets;
using HilTorqueLimiter.Core.Abstractions;
using HilTorqueLimiter.Core.Can;

namespace HilTorqueLimiter.ConsoleApp.Infrastructure;

internal sealed class UdpCanGatewaySink : ICanSink
{
    private readonly UdpClient _client = new();
    private readonly IPEndPoint _endPoint;

    public UdpCanGatewaySink(string endpoint)
    {
        string[] parts = endpoint.Split(':', 2, StringSplitOptions.TrimEntries);
        if (parts.Length != 2 || !int.TryParse(parts[1], out int port) || port is < 1 or > 65_535)
        {
            throw new ArgumentException("Gateway must have host:port format.", nameof(endpoint));
        }

        IPAddress[] addresses = Dns.GetHostAddresses(parts[0]);
        IPAddress address = addresses.FirstOrDefault(item => item.AddressFamily == AddressFamily.InterNetwork)
            ?? throw new ArgumentException("Gateway host has no IPv4 address.", nameof(endpoint));
        _endPoint = new IPEndPoint(address, port);
    }

    public async ValueTask SendAsync(CanFrame frame, CancellationToken cancellationToken)
    {
        byte[] packet = UdpCanEnvelope.Encode(frame);
        _ = await _client.SendAsync(packet, _endPoint, cancellationToken).ConfigureAwait(false);
    }

    public ValueTask DisposeAsync()
    {
        _client.Dispose();
        return ValueTask.CompletedTask;
    }
}
