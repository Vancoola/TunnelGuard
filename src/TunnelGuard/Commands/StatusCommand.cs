using TunnelGuard.Firewall;
using TunnelGuard.Networking;

namespace TunnelGuard.Commands;

internal static class StatusCommand
{
    public static async Task<int> ExecuteAsync()
    {
        var pfEnabled = await PfFirewall.IsEnabledAsync();
        var rules = await PfFirewall.GetRulesAsync();
        var token = PfTokenStore.Read();

        var rulesLoaded = !string.IsNullOrWhiteSpace(rules);

        var active =
            pfEnabled &&
            rulesLoaded &&
            token is not null;

        var inactive =
            !rulesLoaded &&
            token is null;

        Console.ForegroundColor = active
            ? ConsoleColor.Green
            : ConsoleColor.Yellow;

        Console.WriteLine(active
            ? "TUNNELGUARD ACTIVE"
            : inactive
                ? "TUNNELGUARD INACTIVE"
                : "TUNNELGUARD INCONSISTENT");

        Console.ResetColor();

        Console.WriteLine();
        Console.WriteLine($"PF enabled: {pfEnabled}");
        Console.WriteLine($"Rules loaded: {rulesLoaded}");
        Console.WriteLine($"Token stored: {token is not null}");

        try
        {
            var tunnel = await VpnDetector.DetectAsync();

            Console.WriteLine(
                $"VPN: {tunnel?.ServiceName ?? "Disconnected"}");

            Console.WriteLine(
                $"Tunnel: {tunnel?.InterfaceName ?? "Unavailable"}");
        }
        catch (Exception exception)
        {
            Console.WriteLine(
                $"VPN detection failed: {exception.Message}");
        }

        if (rulesLoaded)
        {
            Console.WriteLine();
            Console.WriteLine("Firewall rules:");
            Console.WriteLine(rules);
        }

        return active || inactive ? 0 : 1;
    }
}