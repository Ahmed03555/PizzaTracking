using PizzaTracking.Application.Common.Constants;
using PizzaTracking.Application.Common.Interfaces;
using PizzaTracking.Application.Common.Messaging;
using PizzaTracking.Domain.Common;
using PizzaTracking.Domain.Entities;

namespace PizzaTracking.Application.Features.Drivers.Commands.CreateDriver;

internal sealed class CreateDriverCommandHandler(IApplicationDbContext db, IIdentityService identity)
    : ICommandHandler<CreateDriverCommand, Guid>
{
    public async Task<Result<Guid>> Handle(CreateDriverCommand request, CancellationToken cancellationToken)
    {
        var userResult = await identity.RegisterAsync(
            request.Email, request.Password, request.FullName, request.PhoneNumber, Roles.Driver, cancellationToken);

        if (userResult.IsFailure)
            return Result<Guid>.Failure(userResult.Errors);

        var driver = new Driver
        {
            UserId = userResult.Value,
            VehicleInfo = request.VehicleInfo?.Trim(),
            IsActive = true,
            IsAvailable = true
        };

        db.Drivers.Add(driver);
        await db.SaveChangesAsync(cancellationToken);
        return driver.Id;
    }
}
