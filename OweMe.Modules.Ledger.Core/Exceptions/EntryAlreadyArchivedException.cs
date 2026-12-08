using System.Net;
using OweMe.Shared.Abstractions.Errors;

namespace OweMe.Modules.Ledger.Core.Exceptions;

internal class EntryAlreadyArchivedException() : BaseException("Entry is already archived.")
{
    public override HttpStatusCode StatusCode => HttpStatusCode.BadRequest;
}
