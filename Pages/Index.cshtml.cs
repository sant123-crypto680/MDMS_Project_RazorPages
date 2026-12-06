using Microsoft.AspNetCore.Mvc;

namespace MDMS_Project_RazorPages.Pages;

public class IndexModel : AppPageModel
{
    public IActionResult OnGet() => Home();
}
