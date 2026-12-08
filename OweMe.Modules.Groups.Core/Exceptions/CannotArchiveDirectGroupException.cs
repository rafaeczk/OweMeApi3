using System.Net;
using OweMe.Shared.Abstractions.Errors;

namespace OweMe.Modules.Groups.Core.Exceptions;

internal class CannotArchiveDirectGroupException() : BaseException("Direct groups cannot be archived.")
{
    public override HttpStatusCode StatusCode => HttpStatusCode.BadRequest;
}
