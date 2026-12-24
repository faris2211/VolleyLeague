using Market.Application.Modules.League.ClubApplications;
using Market.Application.Modules.League.ClubApplications.Commands;
using Market.Application.Modules.League.ClubApplications.Queries;
using Market.Shared.Constants;

namespace Market.API.Controllers;

[ApiController]
[Authorize(Policy = PolicyNames.Coach)]
[Route("api/club-application/me")]
public sealed class ClubApplicationController(ISender sender) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<ClubApplicationDto>> GetMine(CancellationToken ct)
    {
        var application = await sender.Send(new GetMyClubApplicationQuery(), ct);
        return application is null ? NoContent() : Ok(application);
    }

    [HttpPost]
    public async Task<ActionResult<ClubApplicationDto>> Submit(ClubApplicationInput input, CancellationToken ct)
    {
        var application = await sender.Send(new SubmitClubApplicationCommand(
            input.Name?.Trim() ?? "", input.City?.Trim() ?? "", IsResubmission: false, Version: null), ct);
        return CreatedAtAction(nameof(GetMine), application);
    }

    [HttpPut]
    public async Task<ActionResult<ClubApplicationDto>> Resubmit(ClubApplicationInput input, CancellationToken ct)
    {
        var application = await sender.Send(new SubmitClubApplicationCommand(
            input.Name?.Trim() ?? "", input.City?.Trim() ?? "", IsResubmission: true, Version: input.Version), ct);
        return Ok(application);
    }
}

public sealed record ClubApplicationInput(string? Name, string? City, byte[]? Version);
