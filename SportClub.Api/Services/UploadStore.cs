using SportClub.Domain.Uploads;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Options;
using Microsoft.Net.Http.Headers;

namespace SportClub.Api.Services;

public class UploadOptions
{
    public const string Section = "Uploads";

    // A folder that outlives the container (compose: the volume "uploads"); relative = under the app.
    public string Path { get; set; } = "uploads";
}

// Files people upload (venue logos), in one folder served
// at /files. A new upload always gets a new name, so a file never changes once written and is
// cached for a year; the old one is removed after the row stops pointing at it.
public class UploadStore
{
    public const string RequestPath = "/files";

    private readonly string _root;
    private readonly ILogger<UploadStore> _log;

    public UploadStore(IOptions<UploadOptions> options, IHostEnvironment environment, ILogger<UploadStore> log)
    {
        _root = System.IO.Path.GetFullPath(options.Value.Path, environment.ContentRootPath);
        _log = log;
        Directory.CreateDirectory(_root);
    }

    public IFileProvider Files => new PhysicalFileProvider(_root);

    // Writes the bytes as <folder>/<new id>.<extension> and returns that name.
    public async Task<string> SaveAsync(string folder, string extension, byte[] bytes)
    {
        var name = $"{folder}/{Guid.CreateVersion7():N}.{extension}";
        var path = FullPath(name);
        Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path)!);
        await File.WriteAllBytesAsync(path, bytes);
        return name;
    }

    // A logo (LogoRules): its type read from the bytes, not from the name or the browser's word;
    // saved under folder, its name returned. Anything else is LOGO_INVALID.
    public async Task<string> SaveLogoAsync(string folder, IFormFile? file)
    {
        var maxKb = LogoRules.MaxBytes / 1024;
        if (file is null || file.Length == 0 || file.Length > LogoRules.MaxBytes) throw Errors.LogoInvalid(maxKb);
        using var buffer = new MemoryStream();
        await file.CopyToAsync(buffer);
        var bytes = buffer.ToArray();
        var extension = LogoRules.Extension(bytes) ?? throw Errors.LogoInvalid(maxKb);
        return await SaveAsync(folder, extension, bytes);
    }

    // Best effort: a file left behind costs disk space only.
    public void Delete(string? name)
    {
        if (name is null) return;
        try
        {
            File.Delete(FullPath(name));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            _log.LogWarning(e, "Could not delete upload {Name}", name);
        }
    }

    // A file's bytes (a logo drawn into a PDF); null when there is none or it can't be read.
    public byte[]? Read(string? name)
    {
        if (name is null) return null;
        try
        {
            return File.ReadAllBytes(FullPath(name));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    public static string? Url(string? name) => name is null ? null : $"{RequestPath}/{name}";

    public StaticFileOptions StaticFiles() => new()
    {
        FileProvider = Files,
        RequestPath = RequestPath,
        OnPrepareResponse = context =>
        {
            var headers = context.Context.Response.Headers;
            headers[HeaderNames.CacheControl] = "public, max-age=31536000, immutable";
            headers[HeaderNames.XContentTypeOptions] = "nosniff";
        }
    };

    private string FullPath(string name)
    {
        var path = System.IO.Path.GetFullPath(name, _root);
        if (!path.StartsWith(_root + System.IO.Path.DirectorySeparatorChar, StringComparison.Ordinal))
        {
            throw new InvalidOperationException($"Upload name {name} is outside the upload folder.");
        }
        return path;
    }
}
