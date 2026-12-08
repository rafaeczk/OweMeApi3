using System.Net;
using OweMe.Shared.Abstractions.Errors;

namespace OweMe.Modules.Groups.Core.Exceptions;

internal class CannotModifyDirectGroupException() : BaseException("Cannot modify members or name of a direct group.")
{
    public override HttpStatusCode StatusCode => HttpStatusCode.BadRequest;
}
