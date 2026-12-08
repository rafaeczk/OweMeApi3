using System.Net;
using OweMe.Shared.Abstractions.Errors;

namespace OweMe.Modules.Groups.Core.Exceptions;

internal class DirectGroupAlreadyExistsException() : BaseException("A direct group with this user or ghost already exists.")
{
    public override HttpStatusCode StatusCode => HttpStatusCode.Conflict;
}
