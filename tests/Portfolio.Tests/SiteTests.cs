using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Portfolio.Web.Content;

namespace Portfolio.Tests;

public sealed class SiteTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _http = factory.CreateClient();

    public static TheoryData<string> Pages => new() { "/", "/projects/tikuv", "/projects/debits", "/projects/real-estate" };

    [Theory]
    [MemberData(nameof(Pages))]
    public async Task Page_renders(string url)
    {
        var res = await _http.GetAsync(url);
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        var html = await res.Content.ReadAsStringAsync();
        Assert.Contains("Sarvar", html);
        Assert.Contains("data-en=", html);
        Assert.Contains("data-uz=", html);
    }

    // Узбекский — на латинице: в data-uz не должно быть кириллицы, и у каждого текста есть все три языка
    [Theory]
    [MemberData(nameof(Pages))]
    public async Task Uzbek_is_latin_and_complete(string url)
    {
        var html = await _http.GetStringAsync(url);
        var uz = System.Text.RegularExpressions.Regex.Matches(html, "data-uz=\"([^\"]*)\"").Select(m => m.Groups[1].Value).ToList();
        Assert.NotEmpty(uz);
        Assert.DoesNotContain(uz, v => System.Text.RegularExpressions.Regex.IsMatch(v, "[А-Яа-яЁё]"));
        Assert.Equal(System.Text.RegularExpressions.Regex.Matches(html, "data-ru=").Count, uz.Count);
        Assert.Contains("data-l=\"uz\"", html);
    }

    // Заглушки из макета и утверждения, которые контент-база запрещает публиковать без доказательств
    [Theory]
    [MemberData(nameof(Pages))]
    public async Task No_placeholders_or_unconfirmed_claims(string url)
    {
        var html = await _http.GetStringAsync(url);
        foreach (var bad in new[] { "Имя Фамилия", "First Last", "example.com", "7 лет", "Python", "Название проекта", "запущенных систем", "Dayana", "Портрет · 4:5", "Повторить анимацию" })
            Assert.DoesNotContain(bad, html);
    }

    [Theory]
    [InlineData("/projects/nope")]
    [InlineData("/projects/alime-med")]
    [InlineData("/no-such-page")]
    public async Task Unknown_or_unpublished_pages_are_404(string url)
    {
        var res = await _http.GetAsync(url);
        Assert.Equal(HttpStatusCode.NotFound, res.StatusCode);
        Assert.Contains("ошибка 404", await res.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Home_shows_career_years_from_start_date()
    {
        var html = await _http.GetStringAsync("/");
        var years = new Profile { Name = new("S", "S", "S"), Role = new("", "", ""), Title = new("", "", ""), Description = new("", "", ""), CareerStart = new DateOnly(2022, 10, 1) }
            .CareerYears(DateOnly.FromDateTime(DateTime.Now));
        Assert.Contains("data-count=\"" + years + "\"", html);
    }

    [Fact]
    public async Task Api_returns_only_published_projects()
    {
        using var doc = JsonDocument.Parse(await _http.GetStringAsync("/api/content"));
        var slugs = doc.RootElement.GetProperty("projects").EnumerateArray().Select(p => p.GetProperty("slug").GetString()).ToList();
        Assert.Equal(["tikuv", "debits", "real-estate"], slugs);
    }

    [Fact]
    public async Task Service_endpoints_work()
    {
        Assert.Equal(HttpStatusCode.OK, (await _http.GetAsync("/healthz")).StatusCode);
        Assert.Contains("/projects/tikuv", await _http.GetStringAsync("/sitemap.xml"));
        Assert.Contains("Sitemap:", await _http.GetStringAsync("/robots.txt"));
        Assert.Equal(HttpStatusCode.OK, (await _http.GetAsync("/css/site.css")).StatusCode);
    }

    [Fact]
    public async Task Cv_is_404_until_file_is_added()
    {
        var hasCv = File.Exists(Path.Combine(AppContext.BaseDirectory, "wwwroot", "files", "cv.pdf"));
        var res = await _http.GetAsync("/cv");
        Assert.Equal(hasCv ? HttpStatusCode.OK : HttpStatusCode.NotFound, res.StatusCode);
    }
}

public sealed class PluralTests
{
    private static readonly Plural Years = new(["год", "года", "лет"], ["year", "years"], ["yil"]);

    [Theory]
    [InlineData(1, "год", "year")]
    [InlineData(2, "года", "years")]
    [InlineData(4, "года", "years")]
    [InlineData(5, "лет", "years")]
    [InlineData(11, "лет", "years")]
    [InlineData(12, "лет", "years")]
    [InlineData(21, "год", "years")]
    [InlineData(22, "года", "years")]
    public void Russian_and_english_forms(int n, string ru, string en)
    {
        var l = Years.For(n);
        Assert.Equal(ru, l.Ru);
        Assert.Equal(en, l.En);
        Assert.Equal("yil", l.Uz);
    }

    [Fact]
    public void Text_without_uzbek_is_rejected()
    {
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<L>("""{"ru": "Опыт", "en": "Experience"}"""));
        Assert.Equal("Tajriba", JsonSerializer.Deserialize<L>("""{"uz": "Tajriba", "ru": "Опыт", "en": "Experience"}""")!.Uz);
    }

    [Fact]
    public void Content_file_is_valid()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "data", "content.json");
        var c = ContentStore.Load(path);
        Assert.NotEmpty(c.Published);
    }
}
