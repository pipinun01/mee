using System.Text;
using System.Text.Encodings.Web;
using System.Text.Unicode;
using Microsoft.Extensions.WebEncoders;
using System.Xml.Linq;
using Portfolio.Web.Content;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorPages();
// Кириллица в HTML как есть, а не &#x...; — короче страница и читаемый исходный код
builder.Services.Configure<WebEncoderOptions>(o => o.TextEncoderSettings = new TextEncoderSettings(UnicodeRanges.All));
builder.Services.AddSingleton<ContentStore>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddResponseCompression(o => o.EnableForHttps = true);
builder.Services.AddHealthChecks();

var app = builder.Build();

// Ошибка в content.json должна остановить запуск, а не всплыть на первом запросе.
_ = app.Services.GetRequiredService<ContentStore>();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/error");
    app.UseHsts();
}

app.UseResponseCompression();

app.Use(async (ctx, next) =>
{
    var h = ctx.Response.Headers;
    h["X-Content-Type-Options"] = "nosniff";
    h["Referrer-Policy"] = "strict-origin-when-cross-origin";
    h["Permissions-Policy"] = "camera=(), microphone=(), geolocation=()";
    await next();
});

app.UseStatusCodePagesWithReExecute("/not-found");

app.UseStaticFiles(new StaticFileOptions
{
    OnPrepareResponse = ctx =>
    {
        // css и js подключаются с ?v=хеш, поэтому их можно кешировать надолго
        var versioned = ctx.Context.Request.Query.ContainsKey("v");
        ctx.Context.Response.Headers.CacheControl = versioned ? "public,max-age=31536000,immutable" : "public,max-age=3600";
    },
});

app.UseRouting();
app.MapRazorPages();
app.MapHealthChecks("/healthz");

// Весь опубликованный контент одним JSON — для резюме, ботов и будущих клиентов.
app.MapGet("/api/content", (ContentStore store) =>
{
    var c = store.Current;
    return Results.Json(new
    {
        c.Profile,
        c.Links,
        c.Home,
        c.Jobs,
        Projects = c.Published,
    }, ContentStore.Json);
});

app.MapGet("/api/projects/{slug}", (string slug, ContentStore store) =>
    store.Current.Find(slug) is { } p ? Results.Json(p, ContentStore.Json) : Results.NotFound());

app.MapGet("/cv", (ContentStore store, IWebHostEnvironment env) =>
{
    if (!store.HasCv) return Results.NotFound();
    var file = env.WebRootFileProvider.GetFileInfo(store.Current.Links.Cv!);
    return Results.File(file.PhysicalPath!, "application/pdf", "Sarvar-CV.pdf");
});

app.MapGet("/robots.txt", (HttpContext ctx) =>
    Results.Text("User-agent: *\nAllow: /\nSitemap: " + BaseUrl(ctx) + "/sitemap.xml\n", "text/plain", Encoding.UTF8));

app.MapGet("/sitemap.xml", (HttpContext ctx, ContentStore store) =>
{
    XNamespace ns = "http://www.sitemaps.org/schemas/sitemap/0.9";
    var urls = new[] { "/" }.Concat(store.Current.Published.Select(p => "/projects/" + p.Slug));
    var doc = new XDocument(new XElement(ns + "urlset", urls.Select(u => new XElement(ns + "url", new XElement(ns + "loc", BaseUrl(ctx) + u)))));
    return Results.Text(doc.Declaration + doc.ToString(), "application/xml", Encoding.UTF8);
});

app.Run();

string BaseUrl(HttpContext ctx) =>
    (app.Configuration["Site:BaseUrl"] is { Length: > 0 } b ? b : ctx.Request.Scheme + "://" + ctx.Request.Host).TrimEnd('/');

public partial class Program;
