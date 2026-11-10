using FluentValidation;

namespace PizzaTracking.Application.Features.Pizzas.Commands.UploadPizzaImage;

internal sealed class UploadPizzaImageCommandValidator : AbstractValidator<UploadPizzaImageCommand>
{
    private const long MaxBytes = 5 * 1024 * 1024; // 5 MB
    private static readonly string[] AllowedExtensions = { ".jpg", ".jpeg", ".png", ".webp" };

    public UploadPizzaImageCommandValidator()
    {
        RuleFor(x => x.PizzaId).NotEmpty();
        RuleFor(x => x.Length).GreaterThan(0).LessThanOrEqualTo(MaxBytes);
        RuleFor(x => x.FileName)
            .Must(name => AllowedExtensions.Contains(Path.GetExtension(name).ToLowerInvariant()))
            .WithMessage("Only JPEG, PNG and WebP images are allowed.");
    }
}
