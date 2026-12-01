using TunnelGuard.Configuration;
using TunnelGuard.Firewall;
using TunnelGuard.Networking;

namespace TunnelGuard.Commands;

internal static class EnableCommand
{
    public static async Task<int> ExecuteAsync()
    {
        var existingToken = PfTokenStore.Read();
        var pfEnabled = await PfFirewall.IsEnabledAsync();
        var rulesLoaded = await PfFirewall.HasRulesAsync();

        if (existingToken is not null)
        {
            if (pfEnabled && rulesLoaded)
            {
                Console.WriteLine("TunnelGuard is already enabled.");
                return 0;
            }

            throw new InvalidOperationException(
                "Inconsistent firewall state. Run disable first.");
        }

        if (rulesLoaded)
            throw new InvalidOperationException(
                "Orphaned TunnelGuard rules detected.");

        if (pfEnabled)
            throw new InvalidOperationException(
                "PF is already enabled by another service.");

        var rootRules = await PfFirewall.GetRootRulesAsync();

        if (!rootRules.Contains(
                "anchor \"com.apple/*\"",
                StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                "Required parent anchor is missing.");
        }

        var options = await ConfigurationLoader.LoadAsync();

        var tunnel = await VpnDetector.DetectAsync()
            ?? throw new InvalidOperationException(
                "No active VPN detected.");

        var topology =
            await NetworkInterfaceResolver.ResolveAsync(tunnel);

        var rules = PfRuleBuilder.Build(topology, options);

        await PfFirewall.ValidateAsync(rules);

        await PfFirewall.LoadAsync(rules);
        await PfFirewall.FlushStatesAsync();

        var token = await PfFirewall.AcquireTokenAsync();

        try
        {
            PfTokenStore.Save(token);
        }
        catch
        {
            Console.Error.WriteLine(
                "Failed to persist PF token.");

            Console.Error.WriteLine(
                $"Recovery token: {token}");

            throw;
        }

        if (!await PfFirewall.IsEnabledAsync() ||
            !await PfFirewall.HasRulesAsync())
        {
            throw new InvalidOperationException(
                "Unable to verify firewall activation.");
        }

        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine("TunnelGuard enabled.");
        Console.ResetColor();

        Console.WriteLine($"VPN: {tunnel.ServiceName}");
        Console.WriteLine($"Tunnel: {tunnel.InterfaceName}");
        Console.WriteLine($"Interface: {topology.PhysicalInterface}");
        Console.WriteLine($"IPv6 route: {topology.SupportsIPv6}");
        Console.WriteLine($"Endpoints: {options.Endpoints.Length}");

        return 0;
    }
}