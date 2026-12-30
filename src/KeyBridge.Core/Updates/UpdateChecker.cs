using System.Text.Json;

namespace KeyBridge.Core.Updates;

public sealed record UpdateCheckResult(
    bool Succeeded,
    bool IsUpdateAvailable,
    Version CurrentVersion,
    Version? LatestVersion = null,
    string? ReleaseUrl = null,
    string? DownloadUrl = null,
    string? Notes = null);

/// <summary>
/// Checks the repository's version.json manifest for newer releases and downloads updates.
/// </summary>
public sealed class UpdateChecker
{
    public const string DefaultManifestUrl =
        "https://raw.githubusercontent.com/MoaazBesher/keyBridge/main/version.json";

    public const string DefaultReleasesUrl =
        "https://github.com/MoaazBesher/keyBridge/releases/latest";

    public const string DefaultDownloadUrl =
        "https://github.com/MoaazBesher/keyBridge/releases/latest/download/KeyBridge.exe";

    private static readonly HttpClient SharedHttpClient = new()
    {
        Timeout = TimeSpan.FromSeconds(15)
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

            string downloadUrl = root.TryGetProperty("downloadUrl", out var dlProp) &&
                                 !string.IsNullOrWhiteSpace(dlProp.GetString())
                ? dlProp.GetString()!
                : DefaultDownloadUrl;

            string notes = root.TryGetProperty("notes", out var notesProp)
                ? notesProp.GetString() ?? string.Empty
                : string.Empty;

            bool isNewer = latestVersion > NormalizeVersion(currentVersion);
            return new UpdateCheckResult(true, isNewer, currentVersion, latestVersion, releaseUrl, downloadUrl, notes);
        }
        catch
        {
            return new UpdateCheckResult(false, false, currentVersion);
        }
    }

    public async Task<bool> DownloadUpdateAsync(
        string downloadUrl,
        string destinationPath,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (File.Exists(destinationPath) && new FileInfo(destinationPath).Length > 100_000)
            {
                return true;
            }

            string? dir = Path.GetDirectoryName(destinationPath);
            if (!string.IsNullOrEmpty(dir))
            {
                Directory.CreateDirectory(dir);
            }

            using var response = await SharedHttpClient.GetAsync(
                downloadUrl,
                HttpCompletionOption.ResponseHeadersRead,
                cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                return false;
            }

            string tempPath = destinationPath + ".tmp";
            await using (var src = await response.Content.ReadAsStreamAsync(cancellationToken))
            await using (var dst = File.Create(tempPath))
            {
                await src.CopyToAsync(dst, cancellationToken);
            }

            if (new FileInfo(tempPath).Length < 100_000)
            {
                File.Delete(tempPath);
                return false;
            }

            File.Move(tempPath, destinationPath, overwrite: true);
            return true;
        }
        catch
        {
            return false;
        }
    }

    private static Version NormalizeVersion(Version v) =>
        new(Math.Max(0, v.Major), Math.Max(0, v.Minor), Math.Max(0, v.Build));
}
