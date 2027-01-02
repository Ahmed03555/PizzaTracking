using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PizzaTracking.Application.Common.Constants;
using PizzaTracking.Application.Common.Interfaces;
using PizzaTracking.Application.Common.Messaging;
using PizzaTracking.Domain.Common;
using PizzaTracking.Domain.Errors;

namespace PizzaTracking.Application.Features.Pizzas.Commands.UploadPizzaImage;

internal sealed class UploadPizzaImageCommandHandler(
    IApplicationDbContext db,
    IImageService images,
    IBackgroundTaskQueue jobs) : ICommandHandler<UploadPizzaImageCommand>
{
    public async Task<Result> Handle(UploadPizzaImageCommand request, CancellationToken cancellationToken)
    {
        if (!await db.Pizzas.AnyAsync(p => p.Id == request.PizzaId, cancellationToken))
            return PizzaErrors.NotFound;

        if (!images.IsSupportedImage(request.Content))
            return PizzaErrors.InvalidImage;

        // Fast: just copy the stream to disk.
        var tempPath = await images.SaveTemporaryAsync(
            request.Content, Path.GetExtension(request.FileName), cancellationToken);

        var pizzaId = request.PizzaId;

        // Slow: resize + encode WebP, then update DB + drop cache. Runs after the response is sent.
        await jobs.QueueAsync($"optimize-pizza-image:{pizzaId}", async (services, ct) =>
        {
            var imageService = services.GetRequiredService<IImageService>();
            var context = services.GetRequiredService<IApplicationDbContext>();
            var cache = services.GetRequiredService<ICacheService>();

            var url = await imageService.OptimizePizzaImageAsync(tempPath, pizzaId, ct);

            var pizza = await context.Pizzas.FirstOrDefaultAsync(p => p.Id == pizzaId, ct);
            if (pizza is null) return;

            pizza.ImageUrl = url;
            await context.SaveChangesAsync(ct);
            await cache.RemoveByTagAsync(CacheKeys.Tags.Pizzas, ct);
        }, cancellationToken, JobLane.Slow);

        return Result.Success();
    }
}
