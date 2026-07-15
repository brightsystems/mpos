namespace MposApi.Application.Options;

public sealed class ClientAppOptions
{
    public const string SectionName = "ClientApps";

    public string Id { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string Secret { get; set; } = string.Empty;

    public string[] AllowedOrigins { get; set; } = [];
}

public sealed class ClientAppsOptions
{
    public List<ClientAppOptions> Apps { get; set; } = [];
}
