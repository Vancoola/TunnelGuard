namespace TunnelGuard.Networking;

internal sealed record VpnTunnel(
    Guid ServiceId,
    string ServiceName,
    string InterfaceName);