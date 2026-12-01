using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;
using TunnelGuard.Firewall;

namespace TunnelGuard.Infrastructure;

internal static partial class ProcessLock
{
    private const int LockExclusive = 2;
    private const int LockNonBlocking = 4;
    private const int WouldBlock = 35;

    public static FileStream Acquire()
    {
        if (!OperatingSystem.IsMacOS())
            throw new PlatformNotSupportedException();

        if (GetEffectiveUserId() != 0)
            throw new UnauthorizedAccessException(
                "TunnelGuard must be run as root.");

        Directory.CreateDirectory(
            PfConstants.StateDirectory,
            PfConstants.DirectoryMode);

        var directory = new DirectoryInfo(
            PfConstants.StateDirectory);

        if (directory.LinkTarget is not null ||
            File.GetUnixFileMode(directory.FullName) !=
            PfConstants.DirectoryMode)
        {
            throw new InvalidOperationException(
                "Unsafe state directory.");
        }

        FileStream stream;

        try
        {
            stream = new FileStream(
                PfConstants.LockFilePath,
                new FileStreamOptions
                {
                    Mode = FileMode.OpenOrCreate,
                    Access = FileAccess.ReadWrite,
                    Share = FileShare.None,
                    UnixCreateMode = PfConstants.FileMode
                });
        }
        catch (IOException exception)
            when (exception.HResult == WouldBlock)
        {
            throw new InvalidOperationException(
                "Another TunnelGuard instance is running.",
                exception);
        }

        if (Flock(
                stream.SafeFileHandle,
                LockExclusive | LockNonBlocking) == 0)
        {
            return stream;
        }

        var error = Marshal.GetLastPInvokeError();

        stream.Dispose();

        if (error == WouldBlock)
            throw new InvalidOperationException(
                "Another TunnelGuard instance is running.");

        throw new InvalidOperationException(
            $"Unable to acquire process lock (errno: {error}).");
    }

    [LibraryImport(
        "libSystem.B.dylib",
        EntryPoint = "flock",
        SetLastError = true)]
    private static partial int Flock(
        SafeFileHandle descriptor,
        int operation);

    [LibraryImport(
        "libSystem.B.dylib",
        EntryPoint = "geteuid")]
    private static partial uint GetEffectiveUserId();
}