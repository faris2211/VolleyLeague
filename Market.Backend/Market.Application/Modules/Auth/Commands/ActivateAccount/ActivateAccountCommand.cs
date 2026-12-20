namespace Market.Application.Modules.Auth.Commands.ActivateAccount;

public sealed class ActivateAccountCommand : IRequest
{
    public string Token { get; init; } = string.Empty;
}
