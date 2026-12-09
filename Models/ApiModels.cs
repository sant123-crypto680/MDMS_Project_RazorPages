namespace MDMS_Project_RazorPages.Models;

/// <summary>
/// Represents the outcome wrapper and status metadata returned by MDMS API calls.
/// </summary>
public class ApiCall<T>
{
    public bool Ok { get; init; }
    public int Status { get; init; }
    public string? Error { get; init; }
    public T? Data { get; init; }

    /// <summary>
    /// Creates a successful <see cref="ApiCall{T}"/> result with the deserialized payload and HTTP status code.
    /// </summary>
    public static ApiCall<T> Success(T? data, int status) => new() { Ok = true, Status = status, Data = data };

    /// <summary>
    /// Creates a failed <see cref="ApiCall{T}"/> result with the HTTP status code and error message.
    /// </summary>
    public static ApiCall<T> Fail(int status, string error) => new() { Ok = false, Status = status, Error = error };
}

/// <summary>
/// Represents a paginated API response slice and total page calculation.
/// </summary>
public class PagedResult<T>
{
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalCount { get; set; }
    public List<T> Items { get; set; } = new();

    // Guard against division by zero when PageSize is unset or non-positive.
    public int TotalPages => PageSize <= 0 ? 0 : (int)Math.Ceiling(TotalCount / (double)PageSize);
}

public class AuthUserVm
{
    public string Id { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public string? ZoneId { get; set; }
    public string? ZoneName { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public string? Address { get; set; }
    public string Status { get; set; } = string.Empty;
}

public class AuthResponseVm
{
    public string AccessToken { get; set; } = string.Empty;
    public DateTime AccessTokenExpiresAt { get; set; }
    public AuthUserVm? User { get; set; }
}

public class ProfileVm
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public string? Address { get; set; }
    public string Role { get; set; } = string.Empty;
    public string? ZoneId { get; set; }
    public string? ZoneName { get; set; }
    public string? NotificationPrefs { get; set; }
}

public class UserVm
{
    public string Id { get; set; } = string.Empty;
    public string Role { get; set; } = "end_user";
    public string? ZoneId { get; set; }
    public string? ZoneName { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public string? Address { get; set; }
    public string Status { get; set; } = "Active";
    public int MeterCount { get; set; }
    public string? NotificationPrefs { get; set; }
    public DateTime JoinedOn { get; set; }
    public DateTime? DeactivatedOn { get; set; }
}

public class ZoneVm
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Location { get; set; }
    public string? Pincode { get; set; }
    public string? Description { get; set; }
    public string? AdminId { get; set; }
    public string? AdminName { get; set; }
    public string Status { get; set; } = "Active";
    public int TotalMeters { get; set; }
    public DateTime CreatedAt { get; set; }
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
}

public class MeterVm
{
    public string Id { get; set; } = string.Empty;
    public string OwnerId { get; set; } = string.Empty;
    public string? OwnerName { get; set; }
    public string ZoneId { get; set; } = string.Empty;
    public string? ZoneName { get; set; }
    public string TariffId { get; set; } = string.Empty;
    public string? TariffCategory { get; set; }
    public string? Address { get; set; }
    public string Status { get; set; } = "Active";
    public bool IsPrimary { get; set; }
    public double LastReading { get; set; }
    public DateTime? LastReadingAt { get; set; }
    public DateTime InstalledOn { get; set; }
}

public class TariffVm
{
    public string Id { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
}

public class BillVm
{
    public string Id { get; set; } = string.Empty;
    public string UserId { get; set; } = string.Empty;
    public string MeterId { get; set; } = string.Empty;
    public string ZoneId { get; set; } = string.Empty;
    public string BillingMonth { get; set; } = string.Empty;
    public DateTime GeneratedOn { get; set; }
    public DateTime DueDate { get; set; }
    public double OpeningReading { get; set; }
    public double ClosingReading { get; set; }
    public double Consumption { get; set; }
    public decimal TariffRate { get; set; }
    public double PreviousReading { get; set; }
    public double CurrentReading { get; set; }
    public double TotalUnits { get; set; }
    public decimal EnergyCharge { get; set; }
    public decimal FixedCharge { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal Amount { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime? PaidOn { get; set; }
}

public class PaymentTransactionVm
{
    public string Id { get; set; } = string.Empty;
    public string BillId { get; set; } = string.Empty;
    public string Reference { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public string Method { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; }
}

public class BulkCommandSummaryVm
{
    public string RequestId { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public string ZoneId { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public int TotalCommands { get; set; }
    public Dictionary<string, int> StatusCounts { get; set; } = new();
}

public class MeterCommandVm
{
    public string Id { get; set; } = string.Empty;
    public string RequestId { get; set; } = string.Empty;
    public string MeterId { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string? Result { get; set; }
    public string? Error { get; set; }
    public int AttemptCount { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
}

public class BillDayVm
{
    public string Id { get; set; } = string.Empty;
    public string BillId { get; set; } = string.Empty;
    public DateTime Date { get; set; }
    public double Reading { get; set; }
    public double Consumption { get; set; }
    public decimal Cost { get; set; }
}

public class PaymentVm
{
    public string Id { get; set; } = string.Empty;
    public string BillId { get; set; } = string.Empty;
    public string UserId { get; set; } = string.Empty;
    public decimal AmountPaid { get; set; }
    public string Method { get; set; } = string.Empty;
    public string? TransactionRef { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime PaidOn { get; set; }
}

public class NotificationVm
{
    public string Id { get; set; } = string.Empty;
    public string UserId { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public bool IsRead { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class AlertVm
{
    public string Id { get; set; } = string.Empty;
    public string ZoneId { get; set; } = string.Empty;
    public string? ZoneName { get; set; }
    public string? MeterId { get; set; }
    public string Type { get; set; } = string.Empty;
    public string Severity { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public double? Consumption { get; set; }
    public double? Threshold { get; set; }
    public DateOnly? PeriodStart { get; set; }
    public DateOnly? PeriodEnd { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class AuditLogVm
{
    public string Id { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; }
    public string? UserId { get; set; }
    public string? UserName { get; set; }
    public string Action { get; set; } = string.Empty;
    public string Resource { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
}

public class ConsumptionSeriesVm
{
    public string Id { get; set; } = string.Empty;
    public string Scope { get; set; } = string.Empty;
    public string ScopeId { get; set; } = string.Empty;
    public string Range { get; set; } = string.Empty;
    public List<string> Labels { get; set; } = new();
    public List<double> Current { get; set; } = new();
    public List<double> Previous { get; set; } = new();
    public double TotalConsumption { get; set; }
    public double AverageConsumption { get; set; }
    public double MaxUsage { get; set; }
    public double MinUsage { get; set; }
}

public class MeterReadingVm
{
    public string Id { get; set; } = string.Empty;
    public string MeterId { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; }
    public string Granularity { get; set; } = string.Empty;
    public double Reading { get; set; }
    public double Consumption { get; set; }
    public string? Note { get; set; }
}

public class ZoneSettingsVm
{
    public string Id { get; set; } = string.Empty;
    public string ZoneId { get; set; } = string.Empty;
    public double HighConsumptionThreshold { get; set; }
    public double LowConsumptionThreshold { get; set; }
    public double AbnormalReadingFrequency { get; set; }
    public double InactiveMeterHours { get; set; }
    public bool NotifyEmail { get; set; }
    public bool NotifySms { get; set; }
    public bool NotifyInApp { get; set; }
}

public class EnterpriseSettingsVm
{
    public string Id { get; set; } = "1";
    public int DataRetentionDays { get; set; }
    public int AutoLogoutMinutes { get; set; }
    public int AuditLogRetentionDays { get; set; }
    public string TimeZone { get; set; } = "Asia/Kolkata";
    public string DefaultLanguage { get; set; } = "en";
    public string Currency { get; set; } = "INR";
    public string? NotificationDefaults { get; set; }
}

public class UserStatusStatVm
{
    public string Id { get; set; } = string.Empty;
    public int Year { get; set; }
    public string Group { get; set; } = string.Empty;
    public int ActiveCount { get; set; }
    public int DeactivatedCount { get; set; }
}

public class MapZoneVm
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Location { get; set; }
    public string Status { get; set; } = string.Empty;
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
    public string? GoogleMapsUrl { get; set; }
    public int TotalMeters { get; set; }
    public int CustomersCount { get; set; }
    public double MonthlyConsumptionKwh { get; set; }
    public int CriticalAlertsCount { get; set; }
}

public class ConsumptionReportRowVm
{
    public string? ZoneId { get; set; }
    public string? BillingMonth { get; set; }
    public int TotalBills { get; set; }
    public double TotalUnitsKwh { get; set; }
    public decimal TotalAmountInr { get; set; }
}

public class ImportErrorVm
{
    public int Row { get; set; }
    public string Error { get; set; } = string.Empty;
}

public class ImportSampleVm
{
    public string? Id { get; set; }
    public string? Name { get; set; }
    public string? Email { get; set; }
    public string? ZoneId { get; set; }
}

public class ImportResultVm
{
    public bool Preview { get; set; }
    public int ValidCount { get; set; }
    public int ErrorCount { get; set; }
    public List<ImportErrorVm> Errors { get; set; } = new();
    public List<ImportSampleVm> Sample { get; set; } = new();
}

public class MessageVm
{
    public string? Message { get; set; }
}

public class MeterOverviewVm
{
    public string Id { get; set; } = string.Empty;
    public string TariffCategory { get; set; } = string.Empty;
    public double LastReading { get; set; }
    public DateTime? LastReadingAt { get; set; }
    public string Status { get; set; } = string.Empty;
}

public class CurrentBillSummaryVm
{
    public string BillId { get; set; } = string.Empty;
    public string BillingMonth { get; set; } = string.Empty;
    public double ConsumptionUnits { get; set; }
    public decimal Amount { get; set; }
    public DateTime DueDate { get; set; }
    public string Status { get; set; } = string.Empty;
}

public class LastPaymentSummaryVm
{
    public string PaymentId { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public string Method { get; set; } = string.Empty;
    public DateTime PaidOn { get; set; }
}

public class ConsumptionGraphVm
{
    public double Total { get; set; }
    public double Average { get; set; }
    public double Max { get; set; }
    public double Min { get; set; }
    public List<string> Labels { get; set; } = new();
    public List<double> Current { get; set; } = new();
    public List<double> Previous { get; set; } = new();
}

public class RecentBillVm
{
    public string Id { get; set; } = string.Empty;
    public string BillingMonth { get; set; } = string.Empty;
    public double TotalUnits { get; set; }
    public decimal Amount { get; set; }
    public DateTime DueDate { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime? PaidOn { get; set; }
}

public class RecentAlertVm
{
    public string Id { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public string Severity { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}

public class EndUserDashboardVm
{
    public string UserId { get; set; } = string.Empty;
    public string UserName { get; set; } = string.Empty;
    public string ZoneId { get; set; } = string.Empty;
    public string ZoneName { get; set; } = string.Empty;
    public int TotalMeters { get; set; }
    public MeterOverviewVm? PrimaryMeter { get; set; }
    public CurrentBillSummaryVm? CurrentMonthBill { get; set; }
    public decimal OutstandingBalance { get; set; }
    public LastPaymentSummaryVm? LastPayment { get; set; }
    public ConsumptionGraphVm? ConsumptionGraph { get; set; }
    public List<RecentBillVm> RecentBills { get; set; } = new();
    public List<RecentAlertVm> RecentAlerts { get; set; } = new();
}

public class ZoneMeterHealthVm
{
    public int TotalMeters { get; set; }
    public int ActiveMeters { get; set; }
    public int InactiveMeters { get; set; }
    public double HealthPercentage { get; set; }
}

public class ZoneFinancialsVm
{
    public decimal TotalBilledRevenue { get; set; }
    public decimal TotalCollectedRevenue { get; set; }
    public int PendingBillsCount { get; set; }
    public decimal PendingBillsAmount { get; set; }
}

public class ZoneAlertsSummaryVm
{
    public int TotalAlerts { get; set; }
    public int CriticalAlertsCount { get; set; }
    public int WarningAlertsCount { get; set; }
    public int InfoAlertsCount { get; set; }
    public List<RecentAlertVm> RecentAlerts { get; set; } = new();
}

public class ZoneDashboardVm
{
    public string ZoneId { get; set; } = string.Empty;
    public string ZoneName { get; set; } = string.Empty;
    public string AdminName { get; set; } = string.Empty;
    public ZoneMeterHealthVm MeterHealth { get; set; } = new();
    public int TotalCustomers { get; set; }
    public double TotalPowerConsumptionKwh { get; set; }
    public double AverageConsumptionPerCustomerKwh { get; set; }
    public ZoneFinancialsVm Financials { get; set; } = new();
    public ZoneAlertsSummaryVm AlertsSummary { get; set; } = new();
    public ConsumptionGraphVm? ConsumptionTrend { get; set; }
}

public class ZonePerformanceVm
{
    public string ZoneId { get; set; } = string.Empty;
    public string ZoneName { get; set; } = string.Empty;
    public int MetersCount { get; set; }
    public int CustomersCount { get; set; }
    public double ConsumptionKwh { get; set; }
    public decimal RevenueInr { get; set; }
    public decimal PendingAmountInr { get; set; }
}

public class EnterpriseCriticalAlertVm
{
    public string Id { get; set; } = string.Empty;
    public string ZoneId { get; set; } = string.Empty;
    public string ZoneName { get; set; } = string.Empty;
    public string? MeterId { get; set; }
    public string Type { get; set; } = string.Empty;
    public string Severity { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}

public class EnterpriseDashboardVm
{
    public int TotalZones { get; set; }
    public int TotalMeters { get; set; }
    public int TotalCustomers { get; set; }
    public double TotalElectricityConsumptionKwh { get; set; }
    public decimal TotalRevenueInr { get; set; }
    public decimal TotalPendingPaymentsInr { get; set; }
    public int CriticalAlertsCount { get; set; }
    public List<ZonePerformanceVm> ZoneWisePerformance { get; set; } = new();
    public List<EnterpriseCriticalAlertVm> RecentCriticalAlerts { get; set; } = new();
}

public class DownloadedFile
{
    public bool Ok { get; init; }
    public byte[] Bytes { get; init; } = Array.Empty<byte>();
    public string ContentType { get; init; } = "application/octet-stream";
    public string? FileName { get; init; }
    public string? Error { get; init; }
}
