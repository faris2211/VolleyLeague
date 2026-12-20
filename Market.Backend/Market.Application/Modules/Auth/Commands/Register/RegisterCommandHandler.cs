using Market.Shared.Options;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Net;

namespace Market.Application.Modules.Auth.Commands.Register;

public sealed class RegisterCommandHandler(
    IAppDbContext ctx,
    IPasswordHasher<MarketUserEntity> hasher,
    IEmailSender emailSender,
    IOptions<FrontendOptions> frontendOptions,
    TimeProvider timeProvider,
    ILogger<RegisterCommandHandler> logger) : IRequestHandler<RegisterCommand>
{
    public static readonly TimeSpan TokenLifetime = TimeSpan.FromHours(24);
    public static readonly TimeSpan ResendDelay = TimeSpan.FromMinutes(1);

    public async Task Handle(RegisterCommand request, CancellationToken ct)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var now = timeProvider.GetUtcNow().UtcDateTime;
        var user = await ctx.Users.FirstOrDefaultAsync(x => x.Email.ToLower() == email, ct);
        AccountActivationTokenEntity? activation = null;

        if (user is null)
        {
            user = new MarketUserEntity
            {
                Firstname = request.Firstname.Trim(),
                Lastname = request.Lastname.Trim(),
                Email = email,
                Address = request.Address.TrimToNull(),
                City = request.City.TrimToNull(),
                IsCoach = true
            };
            user.PasswordHash = hasher.HashPassword(user, request.Password);
            ctx.Users.Add(user);
        }
        else
        {
            if (!user.IsCoach || !user.IsEnabled || user.EmailConfirmedAtUtc.HasValue ||
                hasher.VerifyHashedPassword(user, user.PasswordHash, request.Password) == PasswordVerificationResult.Failed)
            {
                throw new MarketConflictException("Email je već registrovan.");
            }

            // Repeating registration with the same credentials recovers from an expired or undelivered link.
            activation = await ctx.AccountActivationTokens.SingleOrDefaultAsync(x => x.UserId == user.Id, ct);
            if (activation is not null &&
                (activation.UsedAtUtc.HasValue || activation.ExpiresAtUtc - TokenLifetime + ResendDelay > now))
                return;
        }

        if (activation is null)
        {
            activation = new AccountActivationTokenEntity { User = user };
            ctx.AccountActivationTokens.Add(activation);
        }

        var token = SecureToken.Generate(32);
        activation.TokenHash = SecureToken.Hash(token);
        activation.ExpiresAtUtc = now.Add(TokenLifetime);

        try
        {
            await ctx.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            // A concurrent request has already replaced or consumed this link.
            return;
        }

        var destination = frontendOptions.Value.BaseUrl.TrimEnd('/');
        var link = WebUtility.HtmlEncode($"{destination}/auth/activate-account#token={Uri.EscapeDataString(token)}");
        var name = WebUtility.HtmlEncode(user.Firstname);
        var html = $"""
            <p>Pozdrav {name},</p>
            <p>Potvrdite email adresu da aktivirate trenerski račun za VolleyLeague.</p>
            <p><a href="{link}">Aktiviraj račun</a></p>
            <p>Ako dugme ne radi, kopirajte ovaj link u preglednik:</p>
            <p>{link}</p>
            <p>Link važi {TokenLifetime.TotalHours} sata i možete ga iskoristiti samo jednom.</p>
            """;

        try
        {
            await emailSender.SendAsync(user.Email, "VolleyLeague – aktivacija računa", html, ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "Activation email delivery failed for user {UserId}.", user.Id);
            // Keep the account pending so the coach can request another link through the registration form.
        }
    }
}
