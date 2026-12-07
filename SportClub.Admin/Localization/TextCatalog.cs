using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Primitives;
using Microsoft.Net.Http.Headers;

namespace SportClub.Admin.Localization;

// The text of the user interface: one JSON file per language (Locales/th.json, en.json), nested by
// feature and read here as dotted keys ("nav.home"). Copied from the ecosystem's Shared.Web (which
// also merges a shared set; this web has only its own). Views read them through ViewText
// (@T["key"]); the page scripts get the same texts as a JavaScript module from /locales/{language}.js.
// A key the chosen language doesn't have yet falls back to the default language.
public sealed class TextCatalog
{
    public const string DefaultLanguage = "th";
    // Also in wwwroot/js/services/i18n/i18nHelper.js.
    public const string CookieName = "sportclub.lang";
    public static readonly IReadOnlyList<string> Languages = ["th", "en"];

    private sealed record LanguageTexts(IReadOnlyDictionary<string, string> Texts, string Module, string Version);

    private static readonly JsonSerializerOptions ModuleJson = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    private readonly IFileProvider _files;
    private readonly ILogger<TextCatalog> _logger;
    private volatile IReadOnlyDictionary<string, LanguageTexts> _languages;

    public TextCatalog(IWebHostEnvironment environment, ILogger<TextCatalog> logger)
    {
        _files = environment.ContentRootFileProvider;
        _logger = logger;
        _languages = Load();
        // Edits to the files show up without a restart. A file that can't be read keeps the last good texts.
        ChangeToken.OnChange(() => _files.Watch("Locales/*.json"), Reload);
    }

    // The language to show a visitor. Their stored choice (the cookie) when it is a language this
    // web has; otherwise the first language of the browser's Accept-Language list that this web
    // has, in the browser's order of preference; otherwise the default.
    public static string Resolve(string? choice, IList<StringWithQualityHeaderValue>? browserLanguages = null)
    {
        if (choice != null && Languages.Contains(choice)) return choice;

        // A missing quality means 1. "en-US" counts as "en"; "*" and languages this web lacks are skipped.
        var preferred = (browserLanguages ?? [])
            .Where(language => language.Quality is null or > 0)
            .OrderByDescending(language => language.Quality ?? 1)
            .Select(language => language.Value.Value?.Split('-')[0].ToLowerInvariant())
            .FirstOrDefault(code => code != null && Languages.Contains(code));
        return preferred ?? DefaultLanguage;
    }

    // The text for a key. A key no language has is returned as is, so a typo is visible on the page.
    public string Text(string language, string key) =>
        _languages[language].Texts.TryGetValue(key, out var text) ? text : key;

    // The texts of one language as a JavaScript module, or null for an unknown language.
    public string? Module(string language) =>
        _languages.TryGetValue(language, out var texts) ? texts.Module : null;

    public string? Version(string language) =>
        _languages.TryGetValue(language, out var texts) ? texts.Version : null;

    // The version changes with the content, so browsers can cache the module for good.
    public string ModuleUrl(string language) => $"/locales/{language}.js?v={_languages[language].Version}";

    private void Reload()
    {
        try
        {
            _languages = Load();
        }
        catch (Exception exception) when (exception is JsonException or IOException)
        {
            _logger.LogError(exception, "Could not reload the texts in Locales/; keeping the previous ones.");
        }
    }

    private IReadOnlyDictionary<string, LanguageTexts> Load()
    {
        var fallback = ReadFile(DefaultLanguage);
        var languages = new Dictionary<string, LanguageTexts>();
        foreach (var language in Languages)
        {
            var texts = new Dictionary<string, string>(fallback);
            if (language != DefaultLanguage)
            {
                foreach (var (key, text) in ReadFile(language)) texts[key] = text;
            }

            var module = $"export default {JsonSerializer.Serialize(texts, ModuleJson)};\n";
            var version = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(module)))[..12];
            languages[language] = new LanguageTexts(texts, module, version);
        }
        return languages;
    }

    private Dictionary<string, string> ReadFile(string language)
    {
        var texts = new Dictionary<string, string>();
        var file = _files.GetFileInfo($"Locales/{language}.json");
        if (!file.Exists) return texts;
        using var stream = file.CreateReadStream();
        using var document = JsonDocument.Parse(stream, new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip });
        Flatten(document.RootElement, "", texts);
        return texts;
    }

    private static void Flatten(JsonElement element, string prefix, Dictionary<string, string> texts)
    {
        foreach (var property in element.EnumerateObject())
        {
            var key = prefix.Length == 0 ? property.Name : $"{prefix}.{property.Name}";
            if (property.Value.ValueKind == JsonValueKind.Object) Flatten(property.Value, key, texts);
            else if (property.Value.ValueKind == JsonValueKind.String) texts[key] = property.Value.GetString()!;
        }
    }
}
