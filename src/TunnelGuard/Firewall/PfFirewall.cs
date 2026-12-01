using System.Globalization;
using System.Text.RegularExpressions;
using TunnelGuard.Infrastructure;

namespace TunnelGuard.Firewall;

internal static partial class PfFirewall
{
    #region Diagnostics

    public static async Task<string> GetStatisticsAsync()
    {
        var result = await ExecuteAsync(
            ["-a", PfConstants.AnchorName, "-vvs", "rules"]);

        return result.StandardOutput;
    }

    #endregion

    private static async Task<ProcessResult> ExecuteAsync(
        string[] arguments,
        string? standardInput = null)
    {
        var result = await ProcessRunner.ExecuteAsync(
            SystemPaths.Pfctl,
            arguments,
            standardInput);

        if (!result.IsSuccess)
            throw new InvalidOperationException(
                $"pfctl {string.Join(" ", arguments)} " +
                $"failed ({result.ExitCode}):\n" +
                result.StandardError);

        return result;
    }

    [GeneratedRegex(
        @"^Status:[ \t]+(?<status>Enabled|Disabled)\b",
        RegexOptions.Multiline)]
    private static partial Regex StatusRegex();

    [GeneratedRegex(
        @"^[ \t]*Token[ \t]*:[ \t]*(?<token>[0-9]+)[ \t]*\r?$",
        RegexOptions.Multiline)]
    private static partial Regex TokenRegex();

    #region Rules

    public static Task ValidateAsync(string rules)
    {
        return ExecuteAsync(
            ["-n", "-a", PfConstants.AnchorName, "-f", "-"],
            rules);
    }

    public static Task LoadAsync(string rules)
    {
        return ExecuteAsync(
            ["-a", PfConstants.AnchorName, "-f", "-"],
            rules);
    }

    public static Task ClearAsync()
    {
        return ExecuteAsync(
            ["-a", PfConstants.AnchorName, "-F", "rules"]);
    }

    public static async Task<string> GetRulesAsync()
    {
        var result = await ExecuteAsync(
            ["-a", PfConstants.AnchorName, "-s", "rules"]);

        return result.StandardOutput;
    }

    public static async Task<string> GetRootRulesAsync()
    {
        var result = await ExecuteAsync(["-s", "rules"]);

        return result.StandardOutput;
    }

    #endregion

    #region State

    public static async Task<bool> IsEnabledAsync()
    {
        var result = await ExecuteAsync(["-s", "info"]);

        var match = StatusRegex().Match(result.StandardOutput);

        if (!match.Success)
            throw new InvalidOperationException(
                "Unable to determine PF status.");

        return match.Groups["status"].Value == "Enabled";
    }

    public static async Task<bool> HasRulesAsync()
    {
        return !string.IsNullOrWhiteSpace(await GetRulesAsync());
    }

    public static Task FlushStatesAsync()
    {
        return ExecuteAsync(["-F", "states"]);
    }

    #endregion

    #region Reference counting

    public static async Task<ulong> AcquireTokenAsync()
    {
        var result = await ExecuteAsync(["-E"]);

        var output = result.StandardOutput + "\n" +
                     result.StandardError;

        var match = TokenRegex().Match(output);

        if (!match.Success ||
            !ulong.TryParse(
                match.Groups["token"].Value,
                NumberStyles.None,
                CultureInfo.InvariantCulture,
                out var token))
            throw new InvalidOperationException(
                $"Unable to extract PF token:\n{output}");

        return token;
    }

    public static Task ReleaseTokenAsync(ulong token)
    {
        return ExecuteAsync(
            ["-X", token.ToString(CultureInfo.InvariantCulture)]);
    }

    #endregion
}