using System.Text.Json;

namespace KeyBridge.Core.Updates;

public sealed record UpdateCheckResult(
    bool Succeeded,
    bool IsUpdateAvailable,
    Version CurrentVersion,
    Version? LatestVersion = null,
    string? ReleaseUrl = null,
    string? Notes = null);

/// <summary>
/// Checks the repository's version.json manifest for newer releases.
/// </summary>
public sealed class UpdateChecker
{
    public const string DefaultManifestUrl =
        "https://raw.githubusercontent.com/MoaazBesher/keyBridge/main/version.json";

    public const string DefaultReleasesUrl =
        "https://github.com/MoaazBesher/keyBridge/releases/latest";

    private static readonly HttpClient SharedHttpClient = new()
    {
        Timeout = TimeSpan.FromSeconds(6)
    };

    public async Task<UpdateCheckResult> CheckForUpdatesAsync(
        Version currentVersion,
        string? manifestUrl = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            string url = string.IsNullOrWhiteSpace(manifestUrl) ? DefaultManifestUrl : manifestUrl;
            using var response = await SharedHttpClient.GetAsync(url, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                return new UpdateCheckResult(false, false, currentVersion);
            }

            string json = await response.Content.ReadAsStringAsync(cancellationToken);
            return ParseManifest(json, currentVersion);
        }
        catch
        {
            return new UpdateCheckResult(false, false, currentVersion);
        }
    }

    public static UpdateCheckResult ParseManifest(string json, Version currentVersion)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;

            if (!root.TryGetProperty("version", out var verProp) ||
                !Version.TryParse(verProp.GetString(), out var latestVersion))
            {
                return new UpdateCheckResult(false, false, currentVersion);
            }

            string releaseUrl = root.TryGetProperty("releaseUrl", out var urlProp) &&
                                !string.IsNullOrWhiteSpace(urlProp.GetString())
                ? urlProp.GetString()!
                : DefaultReleasesUrl;

            string notes = root.TryGetProperty("notes", out var notesProp)
                ? notesProp.GetString() ?? string.Empty
                : string.Empty;

            bool isNewer = latestVersion > NormalizeVersion(currentVersion);
            return new UpdateCheckResult(true, isNewer, currentVersion, latestVersion, releaseUrl, notes);
        }
        catch
        {
            return new UpdateCheckResult(false, false, currentVersion);
        }
    }

    private static Version NormalizeVersion(Version v) =>
        new(Math.Max(0, v.Major), Math.Max(0, v.Minor), Math.Max(0, v.Build));
}
