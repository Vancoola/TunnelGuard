using System.Net;
using System.Net.Sockets;
using System.Text.Json;

namespace TunnelGuard.Configuration;

internal static class ConfigurationLoader
{
    public const string DefaultPath =
        "/etc/tunnelguard/config.json";

    public static async Task<GuardOptions> LoadAsync(
        string path = DefaultPath)
    {
        await using var stream = File.OpenRead(path);

        var options = await JsonSerializer.DeserializeAsync(
            stream,
            ConfigurationContext.Default.GuardOptions)
            ?? throw new InvalidOperationException(
                "Configuration is empty.");

        Validate(options);

        return options;
    }

    private static void Validate(GuardOptions options)
    {
        if (options.VpnServiceId == Guid.Empty)
        {
            throw new InvalidOperationException(
                "VPN service ID must not be empty.");
        }

        if (options.Endpoints is not { Length: > 0 })
        {
            throw new InvalidOperationException(
                "At least one VPN endpoint is required.");
        }

        foreach (var endpoint in options.Endpoints)
        {
            if (endpoint is null)
                throw new InvalidOperationException(
                    "Endpoint must not be null.");

            if (!IPAddress.TryParse(
                    endpoint.Address, out var address) ||
                address.AddressFamily != AddressFamily.InterNetwork ||
                address.ToString() != endpoint.Address)
            {
                throw new InvalidOperationException(
                    $"Invalid IPv4 endpoint: {endpoint.Address}");
            }

            if (endpoint.Port == 0)
                throw new InvalidOperationException(
                    "Endpoint port must not be zero.");

            if (endpoint.Protocol is not
                (TransportProtocol.Tcp or TransportProtocol.Udp))
            {
                throw new InvalidOperationException(
                    "Unsupported transport protocol.");
            }
        }
    }
}