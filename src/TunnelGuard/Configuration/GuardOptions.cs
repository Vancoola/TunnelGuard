namespace TunnelGuard.Configuration;

internal sealed record GuardOptions
{
    public required Guid VpnServiceId { get; init; }

    public required EndpointOptions[] Endpoints { get; init; }
}