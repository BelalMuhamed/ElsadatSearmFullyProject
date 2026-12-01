using System.Text.RegularExpressions;
using Application.Services.contract.Files;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace Infrastructure.Services.FileServices;

/// <summary>The <c>FileStorage</c> configuration section (D8).</summary>
public sealed class FileStorageOptions
{
    /// <summary>The configuration section name.</summary>
    public const string SectionName = "FileStorage";

    /// <summary>The folder files are kept in: absolute, or relative to the API's content root. Never under <c>wwwroot</c>.</summary>
    public string LocalRoot { get; set; } = "App_Data/files";
}

/// <summary>
/// <see cref="IFileStorage"/> on the local disk (D8, development and a single server). Keys are
/// checked against a strict pattern and the resolved path must stay inside the root folder.
/// A file is written to a temporary name first and then moved, so a half-written file is never read.
/// </summary>
public sealed partial class LocalFileStorage : IFileStorage
{
    private const string TempSuffix = ".tmp";
    private const int CopyBufferSize = 81920;

    private readonly string _root;

    /// <summary>Resolves and creates the root folder.</summary>
    /// <param name="options">The <c>FileStorage</c> section.</param>
    /// <param name="environment">Gives the content root a relative folder is under.</param>
    public LocalFileStorage(IOptions<FileStorageOptions> options, IHostEnvironment environment)
    {
        var configured = options.Value.LocalRoot;
        _root = Path.GetFullPath(Path.IsPathRooted(configured) ? configured : Path.Combine(environment.ContentRootPath, configured));
        Directory.CreateDirectory(_root);
    }

    /// <inheritdoc />
    public async Task SaveAsync(string key, Stream content, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(content);
        var path = PathOf(key);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);

        var temp = path + TempSuffix;
        await using (var file = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None, CopyBufferSize, useAsync: true))
            await content.CopyToAsync(file, cancellationToken);
        File.Move(temp, path, overwrite: false);
    }

    /// <inheritdoc />
    public Task<Stream?> OpenReadAsync(string key, CancellationToken cancellationToken = default)
    {
        var path = PathOf(key);
        Stream? stream = File.Exists(path)
            ? new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, CopyBufferSize, useAsync: true)
            : null;
        return Task.FromResult(stream);
    }

    /// <inheritdoc />
    public Task DeleteAsync(string key, CancellationToken cancellationToken = default)
    {
        File.Delete(PathOf(key));
        return Task.CompletedTask;
    }

    /// <summary>The full path of a key; throws for a key that isn't system-made or leaves the root.</summary>
    private string PathOf(string key)
    {
        if (string.IsNullOrEmpty(key) || !KeyPattern().IsMatch(key))
            throw new ArgumentException($"Invalid storage key '{key}'.", nameof(key));

        var path = Path.GetFullPath(Path.Combine(_root, key));
        if (!path.StartsWith(_root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException($"Storage key '{key}' leaves the root folder.", nameof(key));
        return path;
    }

    /// <summary><c>yyyy/MM/</c> + 32 hex characters + a short extension.</summary>
    [GeneratedRegex(@"^\d{4}/\d{2}/[0-9a-f]{32}\.[a-z0-9]{1,5}$")]
    private static partial Regex KeyPattern();
}
