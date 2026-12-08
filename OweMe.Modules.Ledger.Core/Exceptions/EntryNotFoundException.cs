using System.Net;
using OweMe.Shared.Abstractions.Errors;

namespace OweMe.Modules.Ledger.Core.Exceptions;

internal class EntryNotFoundException() : BaseException("Entry was not found.")
{
    public override HttpStatusCode StatusCode => HttpStatusCode.NotFound;
}
