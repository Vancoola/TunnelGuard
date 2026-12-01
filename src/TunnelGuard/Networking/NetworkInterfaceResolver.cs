using System.Text.RegularExpressions;
using TunnelGuard.Infrastructure;

namespace TunnelGuard.Networking;

internal static partial class NetworkInterfaceResolver
{
    public static async Task<NetworkTopology> ResolveAsync(
        VpnTunnel tunnel)
    {
        var ipv4Interface = await GetDefaultInterfaceAsync("inet");
        var ipv6Interface = await GetDefaultInterfaceAsync("inet6");

        if (ipv4Interface != tunnel.InterfaceName)
            throw new InvalidOperationException(
                "IPv4 default route does not use the VPN tunnel.");

        var physicalInterface = await GetPhysicalInterfaceAsync();

        return new NetworkTopology(
            tunnel,
            physicalInterface,
            ipv6Interface == tunnel.InterfaceName);
    }

    private static async Task<string?> GetDefaultInterfaceAsync(
        string addressFamily)
    {
        var result = await ProcessRunner.ExecuteAsync(
            SystemPaths.Route,
            ["-n", "get", $"-{addressFamily}", "default"]);

        if (!result.IsSuccess)
            return null;

        var match = RouteInterfaceRegex()
            .Match(result.StandardOutput);

        return match.Success
            ? match.Groups["interface"].Value
            : null;
    }

    private static async Task<string> GetPhysicalInterfaceAsync()
    {
        var result = await ProcessRunner.ExecuteAsync(
            SystemPaths.Netstat,
            ["-rn", "-f", "inet"]);

        if (!result.IsSuccess)
            throw new InvalidOperationException(
                result.StandardError);

        var interfaces = PhysicalInterfaceRegex()
            .Matches(result.StandardOutput)
            .Select(match => match.Groups["interface"].Value)
            .Distinct(StringComparer.Ordinal)
            .ToArray();

        return interfaces.Length switch
        {
            1 => interfaces[0],
            0 => throw new InvalidOperationException(
                "No physical default interface found."),
            _ => throw new InvalidOperationException(
                "Multiple physical default interfaces found.")
        };
    }

    [GeneratedRegex(
        @"^[ \t]*interface:[ \t]*(?<interface>[a-zA-Z0-9]+)[ \t]*\r?$",
        RegexOptions.Multiline)]
    private static partial Regex RouteInterfaceRegex();

    [GeneratedRegex(
        @"^default[ \t]+\S+[ \t]+\S+[ \t]+(?<interface>en[0-9]+)\b",
        RegexOptions.Multiline)]
    private static partial Regex PhysicalInterfaceRegex();
}

internal sealed record NetworkTopology(
    VpnTunnel Tunnel,
    string PhysicalInterface,
    bool SupportsIPv6);