using TunnelGuard.Commands;
using TunnelGuard.Infrastructure;

if (!OperatingSystem.IsMacOS())
{
    Console.Error.WriteLine("Only macOS is supported.");
    return 1;
}

var command = args.FirstOrDefault()?.ToLowerInvariant();

if (command is null or "help" or "--help" or "-h")
{
    PrintHelp();
    return 0;
}

try
{
    using var processLock = ProcessLock.Acquire();

    return command switch
    {
        "enable" => await EnableCommand.ExecuteAsync(),
        "disable" => await DisableCommand.ExecuteAsync(),
        "status" => await StatusCommand.ExecuteAsync(),
        _ => UnknownCommand(command)
    };
}
catch (Exception exception)
{
    Console.ForegroundColor = ConsoleColor.Red;
    Console.Error.WriteLine(exception.Message);
    Console.ResetColor();

    return 1;
}

static int UnknownCommand(string command)
{
    Console.Error.WriteLine($"Unknown command: {command}");
    PrintHelp();

    return 1;
}

static void PrintHelp()
{
    Console.WriteLine("""
                      TunnelGuard — macOS VPN Kill Switch

                      Usage:
                        tunnelguard <command>

                      Commands:
                        enable     Enable firewall protection
                        disable    Disable firewall protection
                        status     Show current firewall state
                        help       Show this help
                      """);
}