using System.Globalization;
using System.Text;

namespace TunnelGuard.Firewall;

internal static class PfTokenStore
{
    public static bool Exists =>
        File.Exists(PfConstants.TokenFilePath);

    public static ulong? Read()
    {
        string content;

        try
        {
            content = File.ReadAllText(PfConstants.TokenFilePath);
        }
        catch (FileNotFoundException)
        {
            return null;
        }

        if (!ulong.TryParse(
                content.Trim(),
                NumberStyles.None,
                CultureInfo.InvariantCulture,
                out var token))
        {
            throw new InvalidOperationException(
                "Invalid PF token file.");
        }

        return token;
    }

    public static void Save(ulong token)
    {
        if (!OperatingSystem.IsMacOS())
            throw new PlatformNotSupportedException();

        var temporaryPath =
            PfConstants.TokenFilePath + $".{Guid.NewGuid():N}.tmp";

        try
        {
            using (var stream = new FileStream(
                       temporaryPath,
                       new FileStreamOptions
                       {
                           Mode = FileMode.CreateNew,
                           Access = FileAccess.Write,
                           Share = FileShare.None,
                           UnixCreateMode = PfConstants.FileMode
                       }))
            {
                var content = Encoding.UTF8.GetBytes(
                    token.ToString(CultureInfo.InvariantCulture));

                stream.Write(content);
                stream.Flush(flushToDisk: true);
            }

            File.Move(
                temporaryPath,
                PfConstants.TokenFilePath,
                overwrite: false);
        }
        finally
        {
            File.Delete(temporaryPath);
        }
    }

    public static void Delete() =>
        File.Delete(PfConstants.TokenFilePath);
}