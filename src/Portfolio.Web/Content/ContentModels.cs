using System.Text.Json;
using System.Text.Json.Serialization;

namespace Portfolio.Web.Content;

/// <summary>
/// Текст на трёх языках: узбекский (латиница), русский, английский.
/// В JSON задаётся объектом {"uz": "...", "ru": "...", "en": "..."} или одной строкой, если текст одинаковый на всех языках.
/// </summary>
[JsonConverter(typeof(LConverter))]
public sealed record L(string Ru, string En, string Uz)
{
    public static readonly string[] Langs = ["uz", "ru", "en"];

    public string For(string lang) => lang switch { "en" => En, "uz" => Uz, _ => Ru };
    public L Append(string tail) => new(Ru + tail, En + tail, Uz + tail);
}

public sealed class LConverter : JsonConverter<L>
{
    public override L Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.String)
        {
            var s = reader.GetString() ?? "";
            return new L(s, s, s);
        }
        if (reader.TokenType != JsonTokenType.StartObject)
            throw new JsonException("Ожидалась строка или объект {uz, ru, en}.");
        string? ru = null, en = null, uz = null;
        while (reader.Read() && reader.TokenType != JsonTokenType.EndObject)
        {
            var name = reader.GetString();
            reader.Read();
            if (string.Equals(name, "ru", StringComparison.OrdinalIgnoreCase)) ru = reader.GetString();
            else if (string.Equals(name, "en", StringComparison.OrdinalIgnoreCase)) en = reader.GetString();
            else if (string.Equals(name, "uz", StringComparison.OrdinalIgnoreCase)) uz = reader.GetString();
            else reader.Skip();
        }
        // Пропуск языка — ошибка: иначе на сайте молча появится русский текст посреди узбекского или английского
        if (ru is null || en is null || uz is null)
            throw new JsonException($"У текста нет перевода ({(uz is null ? "uz " : "")}{(ru is null ? "ru " : "")}{(en is null ? "en" : "")}): «{ru ?? en ?? uz}».");
        return new L(ru, en, uz);
    }

    public override void Write(Utf8JsonWriter writer, L value, JsonSerializerOptions options)
    {
        writer.WriteStartObject();
        writer.WriteString("uz", value.Uz);
        writer.WriteString("ru", value.Ru);
        writer.WriteString("en", value.En);
        writer.WriteEndObject();
    }
}

/// <summary>
/// Подпись к числу с правильной формой слова: ru — [1, 2–4, 5+], en — [1, много].
/// В узбекском после числа слово не меняется, поэтому uz — одна форма.
/// </summary>
public sealed record Plural(string[] Ru, string[] En, string[] Uz)
{
    public L For(int n)
    {
        var a = Math.Abs(n);
        var ru = (a % 10 == 1 && a % 100 != 11) ? Ru[0]
               : (a % 10 is >= 2 and <= 4 && a % 100 is < 12 or > 14) ? Ru[1]
               : Ru[2];
        return new L(ru, a == 1 ? En[0] : En[1], Uz[0]);
    }
}

public sealed class SiteContent
{
    public required Profile Profile { get; init; }
    public required Links Links { get; init; }
    public required HomeContent Home { get; init; }
    public required List<Job> Jobs { get; init; }
    public required List<Project> Projects { get; init; }

    [JsonIgnore] public IEnumerable<Project> Published => Projects.Where(p => p.Published);
    public Project? Find(string slug) => Published.FirstOrDefault(p => string.Equals(p.Slug, slug, StringComparison.OrdinalIgnoreCase));
}

public sealed class Profile
{
    public required L Name { get; init; }
    public required L Role { get; init; }
    public required L Title { get; init; }
    public required L Description { get; init; }
    public required DateOnly CareerStart { get; init; }
    /// <summary>Путь к портрету внутри wwwroot, например "img/portrait.jpg". Пусто — серая заглушка.</summary>
    public string? Photo { get; init; }
    public L? PhotoAlt { get; init; }

    public int CareerYears(DateOnly today)
    {
        var years = today.Year - CareerStart.Year;
        if (today < CareerStart.AddYears(years)) years--;
        return Math.Max(years, 0);
    }
}

public sealed class Links
{
    /// <summary>Ссылка вида https://t.me/username. Пусто — кнопки Telegram нет.</summary>
    public string? Telegram { get; init; }
    public string? Email { get; init; }
    public string? GitHub { get; init; }
    public string? LinkedIn { get; init; }
    /// <summary>PDF-резюме внутри wwwroot. Ссылка появляется, только если файл существует.</summary>
    public string? Cv { get; init; }
    public List<ExtLink> Extra { get; init; } = [];
}

public sealed record ExtLink(L Label, string Url);

public sealed class HomeContent
{
    public required List<L> HeroLines { get; init; }
    public required List<Stat> Stats { get; init; }
    public required Head Projects { get; init; }
    public required Head Experience { get; init; }
    public required Head About { get; init; }
    public required AboutContent AboutBody { get; init; }
    public required ContactsContent Contacts { get; init; }
}

public sealed record Head(L Title, L Note);

/// <summary>Цифра на первом экране. Auto: "careerYears" — полные годы с начала карьеры, "projects" — число опубликованных проектов.</summary>
public sealed class Stat
{
    public int? Value { get; init; }
    public string? Auto { get; init; }
    public required Plural Label { get; init; }
}

public sealed class AboutContent
{
    public required L Lead { get; init; }
    public required List<L> Paragraphs { get; init; }
    public required L DoesTitle { get; init; }
    public required List<Item> Does { get; init; }
    public required L StackTitle { get; init; }
    public required List<StackRow> Stack { get; init; }
}

public sealed record Item(L Title, L Text);
public sealed record StackRow(L Label, string Items);

public sealed class ContactsContent
{
    public required List<L> TitleLines { get; init; }
    public required L Lead { get; init; }
}

public sealed class Job
{
    public required L Period { get; init; }
    public required string Company { get; init; }
    public required L Role { get; init; }
    /// <summary>Абзацы описания; каждый выводится отдельным &lt;p&gt;.</summary>
    public required List<L> Text { get; init; }
    public List<string> Tags { get; init; } = [];
}

public sealed class Project
{
    public required string Slug { get; init; }
    public bool Published { get; init; } = true;
    public required L Name { get; init; }
    public required L Role { get; init; }
    public required L Status { get; init; }
    public required L TitleLead { get; init; }
    public required L TitleResult { get; init; }
    public required L Summary { get; init; }
    public List<Fact> Facts { get; init; } = [];
    public List<ExtLink> Links { get; init; } = [];
    public List<Section> Sections { get; init; } = [];
}

public sealed record Fact(L Label, L Value);

public sealed class Section
{
    public required string Id { get; init; }
    public required L Title { get; init; }
    public List<L> Paragraphs { get; init; } = [];
    public L? Quote { get; init; }
    public List<Step> Steps { get; init; } = [];
    public List<L> List { get; init; } = [];
    public Flow? Flow { get; init; }
    public List<string> Tags { get; init; } = [];
    public L? Note { get; init; }
}

public sealed record Step(L Title, L Text, L? Why);
public sealed record Flow(List<FlowNode> Nodes, L Caption);
public sealed record FlowNode(L Title, L Text);
