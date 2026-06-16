using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;

namespace PcAgent;

public sealed class DiscoveryService(AgentSettings settings) : BackgroundService
{
    public const int DiscoveryPort = 5056;
    private const string Probe = "ZY_REMOTE_DISCOVER_V1";

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var udp = new UdpClient();
        udp.EnableBroadcast = true;
        udp.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
        udp.Client.Bind(new IPEndPoint(IPAddress.Any, DiscoveryPort));

        while (!stoppingToken.IsCancellationRequested)
        {
            UdpReceiveResult result;
            try
            {
                result = await udp.ReceiveAsync(stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch
            {
                await Task.Delay(500, stoppingToken);
                continue;
            }

            var message = Encoding.UTF8.GetString(result.Buffer);
            if (!string.Equals(message.Trim(), Probe, StringComparison.Ordinal))
            {
                continue;
            }

            var response = JsonSerializer.Serialize(new
            {
                type = "zy_remote_agent",
                name = Environment.MachineName,
                port = settings.Port,
                discoveryPort = DiscoveryPort,
                version = settings.Version
            });

            var bytes = Encoding.UTF8.GetBytes(response);
            await udp.SendAsync(bytes, result.RemoteEndPoint, stoppingToken);
        }
    }
}
