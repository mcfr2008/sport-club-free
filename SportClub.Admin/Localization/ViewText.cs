namespace SportClub.Admin.Localization;

// What a view uses to show text in the visitor's language: @T["nav.home"] (injected as T in
// _ViewImports.cshtml). The language is the one stored in the cookie by the language switch
// (wwwroot/js/pages/layout.js); without a choice it follows the browser's languages, and falls
// back to the default language.
public sealed class ViewText(TextCatalog catalog, IHttpContextAccessor accessor)
{
    public string Language { get; } = TextCatalog.Resolve(
        accessor.HttpContext?.Request.Cookies[TextCatalog.CookieName],
        accessor.HttpContext?.Request.GetTypedHeaders().AcceptLanguage);

    public string this[string key] => catalog.Text(Language, key);

    // The languages the visitor could switch to.
    public IEnumerable<string> OtherLanguages => TextCatalog.Languages.Where(language => language != Language);

    // The country whose flag stands for a language on the language switch (Tabler's
    // "flag flag-country-<code>"; the images are in wwwroot/lib/tabler/img/flags). English is the
    // United States' (as in the ecosystem).
    public static string FlagOf(string language) => language switch
    {
        "th" => "th",
        "en" => "us",
        _ => language
    };

    // Where the page scripts load this language's texts from.
    public string CatalogUrl => catalog.ModuleUrl(Language);
}
