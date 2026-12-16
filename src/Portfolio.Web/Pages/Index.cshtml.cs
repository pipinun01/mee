using Microsoft.AspNetCore.Mvc.RazorPages;
using Portfolio.Web.Content;

namespace Portfolio.Web.Pages;

public sealed class IndexModel(ContentStore store, TimeProvider time) : PageModel
{
    public List<(int Value, L Label)> Stats { get; } = [];

    public void OnGet()
    {
        var c = store.Current;
        var today = DateOnly.FromDateTime(time.GetLocalNow().DateTime);
        foreach (var s in c.Home.Stats)
        {
            var value = s.Auto switch
            {
                "careerYears" => c.Profile.CareerYears(today),
                "projects" => c.Published.Count(),
                _ => s.Value ?? 0,
            };
            Stats.Add((value, s.Label.For(value)));
        }
    }
}
