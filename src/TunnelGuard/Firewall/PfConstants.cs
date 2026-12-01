namespace TunnelGuard.Firewall;

internal static class PfConstants
{
    public const string AnchorName = "com.apple/000.TunnelGuard";
    public const string LoopbackInterface = "lo0";

    public const string StateDirectory = "/var/run/tunnelguard";
    public const string TokenFilePath = StateDirectory + "/pf.token";
    public const string LockFilePath = StateDirectory + "/process.lock";

    public const UnixFileMode DirectoryMode =
        UnixFileMode.UserRead |
        UnixFileMode.UserWrite |
        UnixFileMode.UserExecute;

    public const UnixFileMode FileMode =
        UnixFileMode.UserRead |
        UnixFileMode.UserWrite;
}