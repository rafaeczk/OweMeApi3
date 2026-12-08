using System.Net;
using OweMe.Shared.Abstractions.Errors;

namespace OweMe.Modules.Friends.Core.Exceptions;

internal class AlreadyFriendsException() : BaseException("You are already friends with this account.")
{
    public override HttpStatusCode StatusCode => HttpStatusCode.Conflict;
}
