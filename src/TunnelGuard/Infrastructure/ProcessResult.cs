namespace TunnelGuard.Infrastructure;

internal readonly record struct ProcessResult(
    int ExitCode,
    string StandardOutput,
    string StandardError)
{
    public bool IsSuccess => ExitCode == 0;
}