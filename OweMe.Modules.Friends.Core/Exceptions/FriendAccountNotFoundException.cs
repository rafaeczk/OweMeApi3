using System.Net;
using OweMe.Shared.Abstractions.Errors;

namespace OweMe.Modules.Friends.Core.Exceptions;

internal class FriendAccountNotFoundException() : BaseException("Account with the given email was not found.")
{
    public override HttpStatusCode StatusCode => HttpStatusCode.NotFound;
}
