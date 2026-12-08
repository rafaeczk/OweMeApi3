using System.Net;
using OweMe.Shared.Abstractions.Errors;

namespace OweMe.Modules.Groups.Core.Exceptions;

internal class CannotCreateDirectGroupWithSelfException() : BaseException("Cannot create a direct group with yourself.")
{
    public override HttpStatusCode StatusCode => HttpStatusCode.BadRequest;
}
