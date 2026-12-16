using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Portfolio.Web.Content;

namespace Portfolio.Web.Pages;

public sealed class ProjectModel(ContentStore store) : PageModel
{
    public Project? Project { get; private set; }
    public Project? Next { get; private set; }

    public IActionResult OnGet(string slug)
    {
        var all = store.Current.Published.ToList();
        var i = all.FindIndex(p => string.Equals(p.Slug, slug, StringComparison.OrdinalIgnoreCase));
        if (i < 0) return NotFound();
        Project = all[i];
        Next = all.Count > 1 ? all[(i + 1) % all.Count] : null;
        return Page();
    }
}
