using Market.Application.Modules.League.ClubApplications.Commands;
using Market.Application.Modules.League.ClubApplications.Queries;
using Market.Domain.Entities.League;
using Market.Shared.Constants;
using System.Text.Json.Serialization;

namespace Market.API.Controllers;

[ApiController]
[Authorize(Policy = PolicyNames.Admin)]
[Route("api/admin/club-applications")]
public sealed class AdminClubApplicationsController(ISender sender) : ControllerBase
{
    [HttpGet]
    public Task<PageResult<AdminClubApplicationDto>> List([FromQuery] ListClubApplicationsQuery query, CancellationToken ct)
        => sender.Send(query, ct);

    [HttpPut("{id:int}/decision")]
    public async Task<IActionResult> Review(int id, ReviewClubApplicationInput input, CancellationToken ct)
    {
        await sender.Send(new ReviewClubApplicationCommand(id, input.Decision, input.DecisionNote?.Trim(), input.Version), ct);
        return NoContent();
    }
}

public sealed record ReviewClubApplicationInput(
    [property: JsonConverter(typeof(JsonStringEnumConverter<ClubApplicationStatus>))]
    ClubApplicationStatus Decision,
    string? DecisionNote,
    byte[]? Version);
