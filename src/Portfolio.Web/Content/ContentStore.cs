using System.Text.Json;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Primitives;

namespace Portfolio.Web.Content;

/// <summary>
/// Держит контент сайта в памяти. Файл читается при старте и перечитывается при изменении:
/// правка content.json видна без перезапуска. Если новый файл с ошибкой, остаётся прежний контент.
/// </summary>
public sealed class ContentStore : IDisposable
{
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        WriteIndented = true,
    };

    private readonly string _path;
    private readonly IWebHostEnvironment _env;
    private readonly ILogger<ContentStore> _log;
    private readonly PhysicalFileProvider _files;
    private IDisposable? _subscription;
    private volatile SiteContent _current;

    public ContentStore(IWebHostEnvironment env, IConfiguration config, ILogger<ContentStore> log)
    {
        _env = env;
        _log = log;
        _path = Path.GetFullPath(Path.Combine(env.ContentRootPath, config["Content:Path"] ?? "data/content.json"));
        _current = Load(_path);
        _files = new PhysicalFileProvider(Path.GetDirectoryName(_path)!);
        Watch();
    }

    public SiteContent Current => _current;

    /// <summary>Есть ли PDF-резюме в wwwroot.</summary>
    public bool HasCv => !string.IsNullOrWhiteSpace(_current.Links.Cv) && _env.WebRootFileProvider.GetFileInfo(_current.Links.Cv).Exists;

    public bool HasOgImage => _env.WebRootFileProvider.GetFileInfo("img/og.png").Exists;

    public bool HasPhoto => !string.IsNullOrWhiteSpace(_current.Profile.Photo) && _env.WebRootFileProvider.GetFileInfo(_current.Profile.Photo).Exists;

    public static SiteContent Load(string path)
    {
        using var stream = File.OpenRead(path);
        var content = JsonSerializer.Deserialize<SiteContent>(stream, Json)
            ?? throw new InvalidDataException("Файл контента пуст: " + path);
        Validate(content);
        return content;
    }

    public static void Validate(SiteContent c)
    {
        var dup = c.Projects.GroupBy(p => p.Slug, StringComparer.OrdinalIgnoreCase).FirstOrDefault(g => g.Count() > 1);
        if (dup is not null) throw new InvalidDataException("Повторяется slug проекта: " + dup.Key);
        foreach (var p in c.Projects)
        {
            if (!System.Text.RegularExpressions.Regex.IsMatch(p.Slug, "^[a-z0-9-]+$"))
                throw new InvalidDataException("slug может содержать только a-z, 0-9 и дефис: " + p.Slug);
            var ids = p.Sections.GroupBy(s => s.Id).FirstOrDefault(g => g.Count() > 1);
            if (ids is not null) throw new InvalidDataException("Повторяется id раздела в проекте " + p.Slug + ": " + ids.Key);
        }
        if (c.Home.HeroLines.Count == 0) throw new InvalidDataException("Нет заголовка первого экрана (home.heroLines).");
        foreach (var s in c.Home.Stats)
            if (s.Value is null && s.Auto is not ("careerYears" or "projects"))
                throw new InvalidDataException("У цифры на первом экране нет value, а auto не careerYears/projects.");
        foreach (var s in c.Home.Stats)
            if (s.Label.Ru is not { Length: 3 } || s.Label.En is not { Length: 2 } || s.Label.Uz is not { Length: >= 1 })
                throw new InvalidDataException("Подпись к цифре: нужно ru — 3 формы, en — 2, uz — 1.");
    }

    private void Watch()
    {
        IChangeToken token = _files.Watch(Path.GetFileName(_path));
        _subscription = token.RegisterChangeCallback(_ =>
        {
            Thread.Sleep(250);
            try
            {
                _current = Load(_path);
                _log.LogInformation("Контент перечитан из {Path}", _path);
            }
            catch (Exception ex)
            {
                _log.LogError(ex, "Не удалось перечитать {Path}, остаётся прежний контент", _path);
            }
            Watch();
        }, null);
    }

    public void Dispose()
    {
        _subscription?.Dispose();
        _files.Dispose();
    }
}
