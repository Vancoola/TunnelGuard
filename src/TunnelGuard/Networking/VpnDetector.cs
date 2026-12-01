using System.Text.RegularExpressions;
using TunnelGuard.Infrastructure;

namespace TunnelGuard.Networking;

internal static partial class VpnDetector
{
    public static async Task<VpnTunnel?> DetectAsync()
    {
        var services = await ProcessRunner.ExecuteAsync(
            SystemPaths.Scutil,
            ["--nc", "list"]);

        if (!services.IsSuccess)
            throw new InvalidOperationException(
                services.StandardError);

        var matches = ConnectedServiceRegex()
            .Matches(services.StandardOutput);

        if (matches.Count == 0)
            return null;

        if (matches.Count > 1)
            throw new InvalidOperationException(
                "Multiple active VPN services detected.");

        var service = matches[0];

        var rawServiceId = service.Groups["id"].Value;
        var serviceId = Guid.Parse(rawServiceId);
        var serviceName = service.Groups["name"].Value;

        var status = await ProcessRunner.ExecuteAsync(
            SystemPaths.Scutil,
            ["--nc", "status", rawServiceId]);

        if (!status.IsSuccess)
            throw new InvalidOperationException(
                $"Failed to query VPN '{serviceName}' " +
                $"({rawServiceId}): {status.StandardError.Trim()}");

        if (!status.StandardOutput.StartsWith(
                "Connected\n",
                StringComparison.Ordinal))
            return null;

        var interfaces = TunnelInterfaceRegex()
            .Matches(status.StandardOutput)
            .Select(match => match.Groups["interface"].Value)
            .Distinct(StringComparer.Ordinal)
            .ToArray();

        if (interfaces.Length != 1)
            throw new InvalidOperationException(
                "Unable to identify a unique VPN interface.");

        return new VpnTunnel(
            serviceId,
            serviceName,
            interfaces[0]);
    }

    [GeneratedRegex(
        """^[ \t]*\*[ \t]*\(Connected\)[ \t]+(?<id>[a-fA-F0-9-]{36})[ \t]+VPN[ \t]+\([^)]+\)[ \t]+"(?<name>[^"\r\n]+)" """,
        RegexOptions.Multiline | RegexOptions.IgnorePatternWhitespace)]
    private static partial Regex ConnectedServiceRegex();

    [GeneratedRegex(
        @"^[ \t]*InterfaceName[ \t]*:[ \t]*(?<interface>utun[0-9]+)[ \t]*\r?$",
        RegexOptions.Multiline)]
    private static partial Regex TunnelInterfaceRegex();
}