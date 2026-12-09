using System.Text.Json;
using MDMS_Project_RazorPages.Models;
using Microsoft.AspNetCore.Mvc;

namespace MDMS_Project_RazorPages.Pages.Account;

/// <summary>
/// Manages the signed-in user's profile details, notification preferences, and password updates.
/// </summary>
public class ProfileModel : AppPageModel
{
    public ProfileVm? Profile { get; set; }

    [BindProperty]
    public string Name { get; set; } = string.Empty;

    [BindProperty]
    public string Email { get; set; } = string.Empty;

    [BindProperty]
    public string? Phone { get; set; }

    [BindProperty]
    public string? Address { get; set; }

    [BindProperty]
    public bool EmailAlerts { get; set; } = true;

    [BindProperty]
    public bool SmsAlerts { get; set; }

    [BindProperty]
    public string CurrentPassword { get; set; } = string.Empty;

    [BindProperty]
    public string NewPassword { get; set; } = string.Empty;

    [BindProperty]
    public string ConfirmPassword { get; set; } = string.Empty;

    /// <summary>
    /// Loads the signed-in user's profile and notification preferences on initial GET.
    /// </summary>
    public async Task OnGetAsync() => await LoadAsync();

    /// <summary>
    /// Updates notification preferences. Identity and contact details are managed by the utility administrator.
    /// </summary>
    public async Task<IActionResult> OnPostProfileAsync()
    {
        if (string.IsNullOrWhiteSpace(Email))
        {
            Failure("Email is required.");
            await LoadAsync();
            return Page();
        }

        var prefs = JsonSerializer.Serialize(new { email = EmailAlerts, sms = SmsAlerts });
        var result = await Api.PutAsync<MessageVm>("api/Settings/profile", new
        {
            email = Email.Trim(),
            notificationPrefs = prefs
        });

        if (!result.Ok)
        {
            Failure(result.Error);
            await LoadAsync();
            return Page();
        }

        Success("Notification preferences saved.");
        return RedirectToPage();
    }

    /// <summary>
    /// Validates password constraints locally and submits a password change request to the API.
    /// </summary>
    public async Task<IActionResult> OnPostPasswordAsync()
    {
        if (NewPassword.Length < 5)
        {
            Failure("New password must be at least 5 characters.");
            await LoadAsync();
            return Page();
        }

        if (NewPassword != ConfirmPassword)
        {
            Failure("New password and confirmation do not match.");
            await LoadAsync();
            return Page();
        }

        var result = await Api.PostAsync<MessageVm>("api/Auth/change-password", new
        {
            currentPassword = CurrentPassword,
            newPassword = NewPassword
        });

        if (!result.Ok)
        {
            Failure(result.Error);
            await LoadAsync();
            return Page();
        }

        Success("Password changed.");
        return RedirectToPage();
    }

    /// <summary>
    /// Fetches the current profile from the API and populates bound form properties.
    /// </summary>
    private async Task LoadAsync()
    {
        var result = await Api.GetAsync<ProfileVm>("api/Settings/profile");
        if (!result.Ok || result.Data == null)
        {
            Failure(result.Error);
            return;
        }

        Profile = result.Data;
        Name = Profile.Name;
        Email = Profile.Email;
        if (!string.IsNullOrWhiteSpace(Profile.Phone))
        {
            var digits = new string(Profile.Phone.Where(char.IsDigit).ToArray());
            Phone = digits.Length == 12 && digits.StartsWith("91", StringComparison.Ordinal)
                ? digits[2..]
                : digits.Length <= 10
                    ? digits
                    : null;
        }
        Address = Profile.Address;
        if (!string.IsNullOrWhiteSpace(Profile.NotificationPrefs))
        {
            try
            {
                using var doc = JsonDocument.Parse(Profile.NotificationPrefs);
                if (doc.RootElement.TryGetProperty("email", out var email)) EmailAlerts = email.GetBoolean();
                if (doc.RootElement.TryGetProperty("sms", out var sms)) SmsAlerts = sms.GetBoolean();
            }
            catch (JsonException)
            {
                // Fall back to default email alerts enabled if legacy preferences are not valid JSON.
                EmailAlerts = true;
            }
        }
    }
}
