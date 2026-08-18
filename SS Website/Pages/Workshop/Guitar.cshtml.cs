using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace SS_Website.Workshop
{
    [Authorize] // Kept page model for this attribute
    public class IndexModel : PageModel
    {
        public void OnGet()
        {
        } //UNUSED, everything is done using JavaScript in the .cshtml file, see tabs.js (source\repos\SS demo 1\SS Website\wwwroot\js\tabs.js)
    }
}
