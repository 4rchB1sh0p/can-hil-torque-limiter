using System.Net;
using System.Net.Sockets;
using System.Runtime.CompilerServices;
using System.Text.Json;
using HilTorqueLimiter.Core.Abstractions;
using HilTorqueLimiter.Core.Models;

namespace HilTorqueLimiter.ConsoleApp.Telemetry;

internal sealed class UdpTelemetrySource : ITelemetrySource, IDisposable
{
    private readonly UdpClient _client;
    private readonly JsonSerializerOptions _jsonOptions = new(JsonSerializerDefaults.Web);

    public UdpTelemetrySource(IPAddress address, int port)
    {
        _client = new UdpClient(new IPEndPoint(address, port));
    }

    public async IAsyncEnumerable<TelemetrySample> ReadAllAsync(
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            UdpReceiveResult received = await _client.ReceiveAsync(cancellationToken).ConfigureAwait(false);
            TelemetryDatagram? datagram = JsonSerializer.Deserialize<TelemetryDatagram>(received.Buffer, _jsonOptions);
            if (datagram?.WheelSpeedMps is null)
            {
                continue;
            }

            DateTimeOffset timestamp = DateTimeOffset.FromUnixTimeMilliseconds(datagram.TimestampUnixMs);
            yield return new TelemetrySample(
                datagram.Sequence,
                timestamp,
                datagram.VehicleSpeedMps,
                new WheelSpeeds(
                    datagram.WheelSpeedMps.FrontLeft,
                    datagram.WheelSpeedMps.FrontRight,
                    datagram.WheelSpeedMps.RearLeft,
                    datagram.WheelSpeedMps.RearRight),
                datagram.Throttle,
                datagram.Source ?? "udp");
        }
    }

    public void Dispose() => _client.Dispose();

    private sealed record TelemetryDatagram
    {
        public uint Sequence { get; init; }
        public long TimestampUnixMs { get; init; }
        public double VehicleSpeedMps { get; init; }
        public WheelDatagram? WheelSpeedMps { get; init; }
        public double Throttle { get; init; }
        public string? Source { get; init; }
    }

    private sealed record WheelDatagram
    {
        public double FrontLeft { get; init; }
        public double FrontRight { get; init; }
        public double RearLeft { get; init; }
        public double RearRight { get; init; }
    }
}
