using FluentValidation.Results;

namespace Market.Application.Modules.Auth.Commands.ActivateAccount;

public sealed class ActivateAccountCommandHandler(IAppDbContext ctx, TimeProvider timeProvider)
    : IRequestHandler<ActivateAccountCommand>
{
    private const string InvalidTokenMessage = "Link za aktivaciju je nevažeći, iskorišten ili je istekao.";

    public async Task Handle(ActivateAccountCommand request, CancellationToken ct)
    {
        var tokenHash = SecureToken.Hash(request.Token);
        var now = timeProvider.GetUtcNow().UtcDateTime;
        var activation = await ctx.AccountActivationTokens
            .Include(x => x.User)
            .FirstOrDefaultAsync(x => x.TokenHash == tokenHash, ct);

        if (activation is null || activation.UsedAtUtc.HasValue || activation.ExpiresAtUtc <= now ||
            !activation.User.IsEnabled || activation.User.IsDeleted || !activation.User.IsCoach ||
            activation.User.EmailConfirmedAtUtc.HasValue)
        {
            throw InvalidToken();
        }

        activation.UsedAtUtc = now;
        activation.User.EmailConfirmedAtUtc = now;

        try
        {
            await ctx.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw InvalidToken();
        }
    }

    private static ValidationException InvalidToken() =>
        new([new ValidationFailure(nameof(ActivateAccountCommand.Token), InvalidTokenMessage)]);
}
