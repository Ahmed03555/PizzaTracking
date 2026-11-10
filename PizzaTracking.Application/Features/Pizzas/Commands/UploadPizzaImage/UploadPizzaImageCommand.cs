using PizzaTracking.Application.Common.Messaging;

namespace PizzaTracking.Application.Features.Pizzas.Commands.UploadPizzaImage;

/// <summary>
/// Upload a pizza photo. The heavy part (resize + WebP encoding) runs in a background job,
/// so the admin gets "202 Accepted" immediately.
/// </summary>
public sealed record UploadPizzaImageCommand(Guid PizzaId, Stream Content, string FileName, long Length) : ICommand;
