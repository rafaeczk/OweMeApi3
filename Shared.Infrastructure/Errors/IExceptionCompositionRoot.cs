using OweMe.Shared.Abstractions.Errors;

namespace OweMe.Shared.Infrastructure.Errors;

internal interface IExceptionCompositionRoot
{
    ErrorResponse Map(Exception exception);
}
