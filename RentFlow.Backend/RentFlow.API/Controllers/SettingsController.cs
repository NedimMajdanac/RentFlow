using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RentFlow.Application.Modules.Settings.Commands.ChangePassword;
using RentFlow.Application.Modules.Settings.Commands.SignOutEverywhere;
using RentFlow.Application.Modules.Settings.Commands.UpdatePreferences;
using RentFlow.Application.Modules.Settings.Common;
using RentFlow.Application.Modules.Settings.Queries.GetPreferences;
using RentFlow.Application.Modules.Settings.Queries.GetSettings;

namespace RentFlow.WebApi.Controllers;

[ApiController]
[Route("api/settings")]
[Authorize]
public sealed class SettingsController(ISender mediator) : ControllerBase
{
    /// <summary>Everything the settings page shows: account, preferences and information about the application.</summary>
    [HttpGet]
    public Task<SettingsDto> Get(CancellationToken ct) => mediator.Send(new GetSettingsQuery(), ct);

    /// <summary>Only the preferences (a small answer the application asks for when it starts).</summary>
    [HttpGet("preferences")]
    public Task<PreferencesDto> GetPreferences(CancellationToken ct) => mediator.Send(new GetPreferencesQuery(), ct);

    [HttpPut("preferences")]
    public Task<PreferencesDto> UpdatePreferences(UpdatePreferencesCommand command, CancellationToken ct)
        => mediator.Send(command, ct);

    /// <summary>Changes the password; afterwards every session has to sign in again.</summary>
    [HttpPost("change-password")]
    public async Task<IActionResult> ChangePassword(ChangePasswordCommand command, CancellationToken ct)
    {
        await mediator.Send(command, ct);
        return NoContent();
    }

    [HttpPost("sign-out-everywhere")]
    public async Task<IActionResult> SignOutEverywhere(CancellationToken ct)
    {
        await mediator.Send(new SignOutEverywhereCommand(), ct);
        return NoContent();
    }
}