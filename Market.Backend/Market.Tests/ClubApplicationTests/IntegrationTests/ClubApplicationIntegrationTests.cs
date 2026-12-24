using Market.Application.Modules.League.ClubApplications;
using Market.Application.Modules.League.ClubApplications.Queries;
using Market.Application.Common;
using Market.Domain.Entities.Identity;
using Market.Domain.Entities.League;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Net.Http.Json;

namespace Market.Tests.ClubApplicationTests.IntegrationTests;

[Collection(IntegrationTestCollection.Name)]
public sealed class ClubApplicationIntegrationTests(CustomWebApplicationFactory<Program> factory)
{
    private const string Route = "api/club-application/me";
    private const string AdminRoute = "api/admin/club-applications";
    private const string Password = "Coach123!";

    [Fact]
    public async Task CoachCanSubmitOnceAndOnlySeeTheirOwnApplication()
    {
        using var firstCoach = await CreateCoachClientAsync();
        using var secondCoach = await CreateCoachClientAsync();
        var clubName = $"OK {Guid.NewGuid():N}";

        Assert.Equal(HttpStatusCode.NoContent, (await firstCoach.GetAsync(Route)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,
            (await firstCoach.PostAsJsonAsync(Route, new { Name = " ", City = "Tuzla" })).StatusCode);

        var response = await firstCoach.PostAsJsonAsync(Route, new { Name = $" {clubName} ", City = " Tuzla " });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var application = await firstCoach.GetFromJsonAsync<ClubApplicationDto>(response.Headers.Location!);
        Assert.NotNull(application);
        Assert.Equal(clubName, application.Name);
        Assert.Equal("Tuzla", application.City);
        Assert.Equal(ClubApplicationStatus.Submitted, application.Status);
        Assert.Equal(HttpStatusCode.Conflict,
            (await firstCoach.PostAsJsonAsync(Route, new { Name = "Drugi klub", City = "Tuzla" })).StatusCode);

        Assert.Equal(HttpStatusCode.NoContent, (await secondCoach.GetAsync(Route)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await secondCoach.PutAsJsonAsync(Route,
            new { Name = clubName, City = "Zenica", Version = new byte[8] })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict,
            (await secondCoach.PostAsJsonAsync(Route, new { Name = clubName, City = "Zenica" })).StatusCode);
    }

    [Fact]
    public async Task ResubmittingRequiresReturnedStatusAndCurrentVersion()
    {
        using var coach = await CreateCoachClientAsync();
        var clubName = $"OK {Guid.NewGuid():N}";
        (await coach.PostAsJsonAsync(Route, new { Name = clubName, City = "Tuzla" })).EnsureSuccessStatusCode();

        byte[] reviewedVersion = [0, 0, 0, 0, 0, 0, 0, 1];
        var correction = new { Name = clubName, City = "Zenica", Version = reviewedVersion };
        Assert.Equal(HttpStatusCode.Conflict, (await coach.PutAsJsonAsync(Route, correction)).StatusCode);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<DatabaseContext>();
        var stored = await db.ClubApplications.SingleAsync(x => x.Club.Name == clubName);
        stored.Status = ClubApplicationStatus.ReturnedForCorrection;
        stored.DecisionNote = "Ispravite grad kluba.";
        stored.DecidedAtUtc = DateTime.UtcNow;
        // The fixture uses EF InMemory, so there is no database-generated rowversion.
        stored.Version = reviewedVersion;
        await db.SaveChangesAsync();

        var returned = await coach.GetFromJsonAsync<ClubApplicationDto>(Route);
        Assert.NotNull(returned);
        Assert.Equal(ClubApplicationStatus.ReturnedForCorrection, returned.Status);
        Assert.Equal("Ispravite grad kluba.", returned.DecisionNote);
        Assert.Equal(HttpStatusCode.Conflict, (await coach.PutAsJsonAsync(Route,
            new { Name = clubName, City = "Zenica", Version = new byte[8] })).StatusCode);

        var response = await coach.PutAsJsonAsync(Route, correction);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var resubmitted = await response.Content.ReadFromJsonAsync<ClubApplicationDto>();
        Assert.NotNull(resubmitted);
        Assert.Equal("Zenica", resubmitted.City);
        Assert.Equal(ClubApplicationStatus.Submitted, resubmitted.Status);
        Assert.Null(resubmitted.DecisionNote);
        Assert.Null(resubmitted.DecidedAtUtc);
        await db.Entry(stored).ReloadAsync();
        Assert.Equal(ClubApplicationStatus.Submitted, stored.Status);
        Assert.Equal(HttpStatusCode.Conflict, (await coach.PutAsJsonAsync(Route, correction)).StatusCode);
    }

    [Fact]
    public async Task GuestsAndNonCoachesCannotAccessTheApplicationEndpoints()
    {
        using var guest = factory.CreateClient();
        using var admin = await factory.GetAuthenticatedClientAsync();
        var input = new { Name = "OK Test", City = "Mostar", Version = new byte[8] };

        Assert.Equal(HttpStatusCode.Unauthorized, (await guest.GetAsync(Route)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await admin.GetAsync(Route)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await admin.PostAsJsonAsync(Route, input)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await admin.PutAsJsonAsync(Route, input)).StatusCode);
    }

    [Theory]
    [InlineData(ClubApplicationStatus.Approved, null)]
    [InlineData(ClubApplicationStatus.ReturnedForCorrection, "Ispravite grad kluba.")]
    [InlineData(ClubApplicationStatus.Rejected, "Klub ne ispunjava uslove.")]
    public async Task AdminCanDecideSubmittedApplicationAndCoachSeesOutcome(
        ClubApplicationStatus decision, string? decisionNote)
    {
        using var coach = await CreateCoachClientAsync();
        using var admin = await factory.GetAuthenticatedClientAsync();
        var (id, clubName, version) = await SubmitForReviewAsync(coach);

        var pending = await admin.GetFromJsonAsync<PageResult<AdminClubApplicationDto>>(
            $"{AdminRoute}?status=Submitted&search={Uri.EscapeDataString(clubName)}&paging.pageSize=1");
        Assert.NotNull(pending);
        Assert.Equal(1, pending.TotalItems);
        var item = Assert.Single(pending.Items);
        Assert.Equal(id, item.Id);
        Assert.Equal(clubName, item.Application.Name);
        Assert.Equal(version, item.Application.Version);

        var review = new { Decision = decision.ToString(), DecisionNote = decisionNote, Version = version };
        Assert.Equal(HttpStatusCode.NoContent,
            (await admin.PutAsJsonAsync($"{AdminRoute}/{id}/decision", review)).StatusCode);
        var application = await coach.GetFromJsonAsync<ClubApplicationDto>(Route);
        Assert.NotNull(application);
        Assert.Equal(decision, application.Status);
        Assert.Equal(decisionNote, application.DecisionNote);
        Assert.NotNull(application.DecidedAtUtc);
        Assert.Equal(HttpStatusCode.Conflict,
            (await admin.PutAsJsonAsync($"{AdminRoute}/{id}/decision", review)).StatusCode);

        var remaining = await admin.GetFromJsonAsync<PageResult<AdminClubApplicationDto>>(
            $"{AdminRoute}?status=Submitted&search={Uri.EscapeDataString(clubName)}");
        Assert.NotNull(remaining);
        Assert.Empty(remaining.Items);
    }

    [Fact]
    public async Task CoachCannotReviewAndAdminMustGiveReasonAndUseCurrentVersion()
    {
        using var coach = await CreateCoachClientAsync();
        using var admin = await factory.GetAuthenticatedClientAsync();
        var (id, _, version) = await SubmitForReviewAsync(coach);
        var reviewUrl = $"{AdminRoute}/{id}/decision";
        var review = new { Decision = "Rejected", DecisionNote = "Nedostaju podaci.", Version = version };

        Assert.Equal(HttpStatusCode.Forbidden, (await coach.GetAsync(AdminRoute)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await coach.PutAsJsonAsync(reviewUrl, review)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PutAsJsonAsync(reviewUrl,
            new { Decision = "ReturnedForCorrection", DecisionNote = "  ", Version = version })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PutAsJsonAsync(reviewUrl,
            new { Decision = "Rejected", Version = version })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PutAsJsonAsync(reviewUrl,
            new { Decision = "Submitted", Version = version })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await admin.PutAsJsonAsync(reviewUrl,
            new { review.Decision, review.DecisionNote, Version = new byte[8] })).StatusCode);

        var unchanged = await coach.GetFromJsonAsync<ClubApplicationDto>(Route);
        Assert.NotNull(unchanged);
        Assert.Equal(ClubApplicationStatus.Submitted, unchanged.Status);
    }

    private async Task<(int Id, string ClubName, byte[] Version)> SubmitForReviewAsync(HttpClient coach)
    {
        var clubName = $"OK {Guid.NewGuid():N}";
        (await coach.PostAsJsonAsync(Route, new { Name = clubName, City = "Mostar" })).EnsureSuccessStatusCode();

        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<DatabaseContext>();
        var application = await db.ClubApplications.SingleAsync(x => x.Club.Name == clubName);
        // EF InMemory does not generate SQL Server rowversions.
        application.Version = [0, 0, 0, 0, 0, 0, 0, 1];
        await db.SaveChangesAsync();
        return (application.Id, clubName, application.Version);
    }

    private async Task<HttpClient> CreateCoachClientAsync()
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<DatabaseContext>();
        var coach = new MarketUserEntity
        {
            Firstname = "Test",
            Lastname = "Coach",
            Email = $"coach-{Guid.NewGuid():N}@test.local",
            IsCoach = true,
            EmailConfirmedAtUtc = DateTime.UtcNow
        };
        coach.PasswordHash = scope.ServiceProvider.GetRequiredService<IPasswordHasher<MarketUserEntity>>()
            .HashPassword(coach, Password);
        db.Users.Add(coach);
        await db.SaveChangesAsync();

        return await factory.GetAuthenticatedClientAsync(coach.Email, Password);
    }
}
