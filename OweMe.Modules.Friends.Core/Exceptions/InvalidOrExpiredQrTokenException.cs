using System.Net;
using OweMe.Shared.Abstractions.Errors;

namespace OweMe.Modules.Friends.Core.Exceptions;

internal class InvalidOrExpiredQrTokenException() : BaseException("Invalid or expired QR token.")
{
    public override HttpStatusCode StatusCode => HttpStatusCode.Gone;
}
