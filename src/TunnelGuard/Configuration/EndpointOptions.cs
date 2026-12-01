namespace TunnelGuard.Configuration;

internal sealed record EndpointOptions
{
    public required string Address { get; init; }

    public required ushort Port { get; init; }

    public required TransportProtocol Protocol { get; init; }
}