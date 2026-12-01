using TunnelGuard.Firewall;

namespace TunnelGuard.Commands;

internal static class DisableCommand
{
    public static async Task<int> ExecuteAsync()
    {
        var token = PfTokenStore.Read();

        if (token is null)
        {
            if (await PfFirewall.HasRulesAsync())
            {
                throw new InvalidOperationException(
                    "Orphaned firewall rules detected. " +
                    "Manual recovery is required.");
            }

            Console.WriteLine("TunnelGuard is already disabled.");
            return 0;
        }

        await PfFirewall.ClearAsync();
        await PfFirewall.ReleaseTokenAsync(token.Value);

        PfTokenStore.Delete();

        Console.ForegroundColor = ConsoleColor.Yellow;
        Console.WriteLine("TunnelGuard disabled.");
        Console.ResetColor();

        return 0;
    }
}