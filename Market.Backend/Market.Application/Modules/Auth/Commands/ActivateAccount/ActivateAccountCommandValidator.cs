namespace Market.Application.Modules.Auth.Commands.ActivateAccount;

public sealed class ActivateAccountCommandValidator : AbstractValidator<ActivateAccountCommand>
{
    public ActivateAccountCommandValidator()
    {
        RuleFor(x => x.Token).NotEmpty().MaximumLength(128);
    }
}
