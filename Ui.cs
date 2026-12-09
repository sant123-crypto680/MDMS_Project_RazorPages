using System.Text.Json;
using System.Globalization;
using MDMS_Project_RazorPages.Services;

namespace MDMS_Project_RazorPages;

/// <summary>
/// Provides UI formatting helpers for currency, dates, status badges, Chart.js specs, and role labels.
/// </summary>
public static class Ui
{
    /// <summary>
    /// Formats a decimal amount as Indian Rupees with two decimal places.
    /// </summary>
    public static string Inr(decimal value) => "\u20B9" + value.ToString("N2", CultureInfo.GetCultureInfo("en-IN"));

    /// <summary>
    /// Formats a UTC or local <see cref="DateTime"/> in local time as <c>dd MMM yyyy</c>.
    /// </summary>
    public static string When(DateTime value) => value.ToLocalTime().ToString("dd MMM yyyy");

    /// <summary>
    /// Formats a nullable <see cref="DateTime"/>, returning an em-dash when null.
    /// </summary>
    public static string When(DateTime? value) => value.HasValue ? When(value.Value) : "—";

    /// <summary>
    /// Maps a domain status string to its corresponding CSS badge class.
    /// </summary>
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

    /// <summary>Maps bulk command statuses to the colours used by the worker status tracker.</summary>
    public static string CommandBadge(string? status) => (status ?? string.Empty).ToLowerInvariant() switch
    {
        "processing" => "badge info",
        "succeeded" => "badge ok",
        "failed" => "badge bad",
        "pending" or "queued" => "badge neutral",
        _ => "badge neutral"
    };

    /// <summary>
    /// Serializes a Chart.js configuration object to camelCase JSON for client-side rendering.
    /// </summary>
    public static string Chart(object spec) => JsonSerializer.Serialize(spec, MdmsApi.JsonOpts);

    /// <summary>
    /// Converts an internal role identifier into a human-readable display label.
    /// </summary>
    public static string RoleLabel(string? role) => role switch
    {
        "enterprise" => "Enterprise Admin",
        "zone_admin" => "Zone Admin",
        "end_user" => "Customer",
        _ => role ?? "User"
    };
}
