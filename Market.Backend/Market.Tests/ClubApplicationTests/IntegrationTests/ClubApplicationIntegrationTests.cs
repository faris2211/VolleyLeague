using Market.Application.Modules.League.ClubApplications;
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
