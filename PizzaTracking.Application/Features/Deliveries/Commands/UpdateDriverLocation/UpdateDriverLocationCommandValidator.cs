using FluentValidation;

namespace PizzaTracking.Application.Features.Deliveries.Commands.UpdateDriverLocation;

internal sealed class UpdateDriverLocationCommandValidator : AbstractValidator<UpdateDriverLocationCommand>
{
    public UpdateDriverLocationCommandValidator(TimeProvider clock)
    {
        RuleFor(x => x.Latitude).InclusiveBetween(-90, 90);
        RuleFor(x => x.Longitude).InclusiveBetween(-180, 180);

        // Not in the future (30 s tolerance for device clocks) and not older than 2 minutes.
        RuleFor(x => x.RecordedAt)
            .Must(at => at.ToUniversalTime() <= clock.GetUtcNow().UtcDateTime.AddSeconds(30))
            .WithMessage("Timestamp cannot be in the future.")
            .Must(at => at.ToUniversalTime() >= clock.GetUtcNow().UtcDateTime.AddMinutes(-2))
            .WithMessage("Location point is too old.");
    }
}
