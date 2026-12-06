namespace MDMS_Project_RazorPages.Models;

/// <summary>
/// View model representing pagination state and link generation for paged tables.
/// </summary>
public class PagerVm
{
    public int Page { get; set; } = 1;
    public int TotalPages { get; set; }
    public int TotalCount { get; set; }
    public string BasePath { get; set; } = "";
    public string ExtraQuery { get; set; } = "";

    /// <summary>
    /// Builds a page navigation URL preserving any active filter query parameters.
    /// </summary>
    public string Link(int page)
    {
        // Strip leading '&' or '?' so ExtraQuery joins cleanly after "?p={page}".
        var extra = string.IsNullOrEmpty(ExtraQuery) ? "" : "&" + ExtraQuery.TrimStart('&', '?');
        return $"{BasePath}?p={page}{extra}";
    }
}
