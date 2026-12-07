using System.Text.Encodings.Web;
using System.Text.Unicode;
using SportClub.Admin.Localization;
using Microsoft.Extensions.WebEncoders;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();
// Texts of the user interface in each language (Locales/). Views use ViewText (@T["key"]).
builder.Services.AddHttpContextAccessor();
builder.Services.AddSingleton<TextCatalog>();
builder.Services.AddScoped<ViewText>();
// Razor's default encoder writes every non-Latin character as an entity (&#xE15;). Thai text is
// written as it is; the characters that matter in HTML are still escaped.
builder.Services.Configure<WebEncoderOptions>(options => options.TextEncoderSettings = new TextEncoderSettings(UnicodeRanges.All));

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
}
// A status without a page of its own (an address no page has: 404) shows the web's page for it.
app.UseStatusCodePagesWithReExecute("/Home/Status/{0}");

// No other site may show these pages in a frame (clickjacking: a hidden frame over a lure to
// click "cancel" or "accept"); nor may a browser guess a response's type. Scripts and styles come
// only from this site, none inline, so injected markup can't run; the browser reads the API (and
// the logos it serves) at Api:BaseUrl, and QR codes and Tabler's icons are data: URLs.
var apiOrigin = new Uri(app.Configuration["Api:BaseUrl"]!).GetLeftPart(UriPartial.Authority);
var contentSecurityPolicy = string.Join("; ",
    "default-src 'self'", "script-src 'self'", "style-src 'self'", "font-src 'self'",
    $"img-src 'self' data: {apiOrigin}", $"connect-src 'self' {apiOrigin}",
    "object-src 'none'", "base-uri 'self'", "form-action 'self'", "frame-ancestors 'none'");
app.Use(async (context, next) =>
{
    context.Response.Headers.XFrameOptions = "DENY";
    context.Response.Headers.ContentSecurityPolicy = contentSecurityPolicy;
    context.Response.Headers.XContentTypeOptions = "nosniff";
    await next();
});

app.UseRouting();

app.MapStaticAssets();

// The texts of one language as a JavaScript module, for the page scripts. The URL the pages use
// carries the content's version (ViewText.CatalogUrl), so that response can be cached for good.
app.MapGet("/locales/{language}.js", (string language, string? v, TextCatalog catalog, HttpContext context) =>
{
    var module = catalog.Module(language);
    if (module == null) return Results.NotFound();
    context.Response.Headers.CacheControl = v == catalog.Version(language) ? "public, max-age=31536000, immutable" : "no-cache";
    return Results.Text(module, "text/javascript; charset=utf-8");
});

app.MapGet("/health", () => Results.Ok("ok"));

app.MapControllerRoute(
        name: "default",
        pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
