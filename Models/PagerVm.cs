namespace MDMS_Project_RazorPages.Models;

public class PagerVm
{
    public int Page { get; set; } = 1;
    public int TotalPages { get; set; }
    public int TotalCount { get; set; }
    public string BasePath { get; set; } = "";
    public string ExtraQuery { get; set; } = "";

    public string Link(int page)
    {
        var extra = string.IsNullOrEmpty(ExtraQuery) ? "" : "&" + ExtraQuery.TrimStart('&', '?');
        return $"{BasePath}?p={page}{extra}";
    }
}
