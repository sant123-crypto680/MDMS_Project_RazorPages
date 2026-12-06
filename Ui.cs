using System.Text.Json;
using MDMS_Project_RazorPages.Services;

namespace MDMS_Project_RazorPages;

public static class Ui
{
    public static string Inr(decimal value) => "₹" + value.ToString("N2");

    public static string When(DateTime value) => value.ToLocalTime().ToString("dd MMM yyyy");

    public static string When(DateTime? value) => value.HasValue ? When(value.Value) : "—";

    public static string Badge(string? status)
    {
        return (status ?? string.Empty).ToLowerInvariant() switch
        {
            "active" or "paid" or "success" or "resolved" or "acknowledged" => "badge ok",
            "pending" or "warning" => "badge warn",
            "overdue" or "critical" or "deactivated" or "failed" or "inactive" => "badge bad",
            "info" => "badge info",
            _ => "badge neutral"
        };
    }

    public static string Chart(object spec) => JsonSerializer.Serialize(spec, MdmsApi.JsonOpts);

    public static string RoleLabel(string? role) => role switch
    {
        "enterprise" => "Enterprise Admin",
        "zone_admin" => "Zone Admin",
        "end_user" => "Customer",
        _ => role ?? "User"
    };
}
