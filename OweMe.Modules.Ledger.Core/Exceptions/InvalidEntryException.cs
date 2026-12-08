using System.Net;
using OweMe.Shared.Abstractions.Errors;

namespace OweMe.Modules.Ledger.Core.Exceptions;

internal class InvalidEntryException(string message) : BaseException(message)
{
    public override HttpStatusCode StatusCode => HttpStatusCode.BadRequest;
}
