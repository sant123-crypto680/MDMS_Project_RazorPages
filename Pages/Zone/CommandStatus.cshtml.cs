using MDMS_Project_RazorPages.Models;
using MDMS_Project_RazorPages.Security;
using MDMS_Project_RazorPages.Services;
using Microsoft.AspNetCore.Mvc;

namespace MDMS_Project_RazorPages.Pages.Zone;

[AuthorizeRole("zone_admin", "enterprise")]
public class CommandStatusModel : AppPageModel
{
    private static readonly HashSet<string> TerminalStatuses = new(StringComparer.OrdinalIgnoreCase) { "Succeeded", "Failed" };

    public string Id { get; private set; } = string.Empty;
    public BulkCommandSummaryVm? Summary { get; private set; }
    public List<MeterCommandVm> Commands { get; private set; } = new();
    public string? Error { get; private set; }
    public bool IsComplete => Commands.Count > 0 && Commands.All(command => TerminalStatuses.Contains(command.Status));

    public async Task OnGetAsync(string id)
    {
        Id = id;
        var response = await LoadStatusAsync(id);
        if (!response.Ok)
        {
            Error = response.Error;
            return;
        }
        Summary = response.Data!.Summary;
        Commands = response.Data.Commands;
    }

    public async Task<IActionResult> OnGetStatusJsonAsync(string id)
    {
        var response = await LoadStatusAsync(id);
        if (!response.Ok)
        {
            return StatusCode(response.Status is >= 400 and <= 599 ? response.Status : 502,
                new { message = response.Error ?? "The command status could not be loaded." });
        }

        var status = response.Data!;
        return new JsonResult(new
        {
            summary = status.Summary,
            commands = status.Commands,
            complete = status.Commands.Count > 0 && status.Commands.All(command => TerminalStatuses.Contains(command.Status)),
            checkedAt = DateTimeOffset.UtcNow
        });
    }

    private async Task<ApiCall<CommandStatusData>> LoadStatusAsync(string id)
    {
        var client = FeatureApi<MeterCommandApiClient>();
        var summary = await client.GetRequestAsync(id);
        if (!summary.Ok || summary.Data == null)
            return ApiCall<CommandStatusData>.Fail(summary.Status, summary.Error ?? "The command request was not found.");

        var commands = await client.GetCommandsAsync(id);
        if (!commands.Ok || commands.Data == null)
            return ApiCall<CommandStatusData>.Fail(commands.Status, commands.Error ?? "The command results could not be loaded.");

        return ApiCall<CommandStatusData>.Success(new CommandStatusData(summary.Data, commands.Data), 200);
    }

    private sealed record CommandStatusData(BulkCommandSummaryVm Summary, List<MeterCommandVm> Commands);
}
