using System.Net;
using OweMe.Shared.Abstractions.Errors;

namespace OweMe.Modules.Groups.Core.Exceptions;

internal class GhostAlreadyInGroupException() : BaseException("A ghost with this name is already a member of this group.")
{
    public override HttpStatusCode StatusCode => HttpStatusCode.Conflict;
}
