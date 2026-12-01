using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using TunnelGuard.Configuration;
using TunnelGuard.Networking;

namespace TunnelGuard.Firewall;

internal static partial class PfRuleBuilder
{
    public static string Build(
        NetworkTopology topology,
        GuardOptions options)
    {
        if (topology.Tunnel.ServiceId != options.VpnServiceId)
            throw new InvalidOperationException(
                "VPN service does not match configuration.");

        var tunnel = topology.Tunnel.InterfaceName;
        var physical = topology.PhysicalInterface;

        if (!TunnelInterfaceRegex().IsMatch(tunnel) ||
            !PhysicalInterfaceRegex().IsMatch(physical))
        {
            throw new InvalidOperationException(
                "Invalid network interface.");
        }

        var builder = new StringBuilder(512);

        // Localhost
        builder.AppendLine(
            $"pass quick on {PfConstants.LoopbackInterface} all no state");

        // IPv4 tunnel
        builder.AppendLine(
            $"pass quick on {tunnel} inet all no state");

        // IPv6 tunnel
        if (topology.SupportsIPv6)
        {
            builder.AppendLine(
                $"pass quick on {tunnel} inet6 all no state");
        }

        // Trusted VPN endpoints
        foreach (var endpoint in options.Endpoints.Distinct())
        {
            AppendEndpointRule(builder, physical, endpoint);
        }

        // Default deny
        builder.AppendLine("block drop quick all");

        return builder.ToString();
    }

    private static void AppendEndpointRule(
        StringBuilder builder,
        string physicalInterface,
        EndpointOptions endpoint)
    {
        var protocol = endpoint.Protocol switch
        {
            TransportProtocol.Tcp => "tcp",
            TransportProtocol.Udp => "udp",
            _ => throw new InvalidOperationException(
                "Unsupported transport protocol.")
        };

        builder.Append(
            CultureInfo.InvariantCulture,
            $"pass out quick on {physicalInterface} inet proto {protocol} " +
            $"from any to {endpoint.Address} port {endpoint.Port}");

        if (endpoint.Protocol == TransportProtocol.Tcp)
            builder.Append(" flags any");

        builder.AppendLine(" keep state (if-bound)");
    }

    [GeneratedRegex(@"\Autun[0-9]+\z")]
    private static partial Regex TunnelInterfaceRegex();

    [GeneratedRegex(@"\Aen[0-9]+\z")]
    private static partial Regex PhysicalInterfaceRegex();
}