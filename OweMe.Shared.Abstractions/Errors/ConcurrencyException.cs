using System.Net;

namespace OweMe.Shared.Abstractions.Errors;

public sealed class ConcurrencyException : Exception
{
    public HttpStatusCode StatusCode => HttpStatusCode.Conflict;
}
