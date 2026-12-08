using System.Net;
using OweMe.Shared.Abstractions.Errors;

namespace OweMe.Modules.Groups.Core.Exceptions;

internal class MemberAlreadyInGroupException() : BaseException("Account is already a member of this group.")
{
    public override HttpStatusCode StatusCode => HttpStatusCode.Conflict;
}
