using System.Net;
using OweMe.Shared.Abstractions.Errors;

namespace OweMe.Modules.Groups.Core.Exceptions;

internal class AccountNotFoundException() : BaseException("Account was not found.")
{
    public override HttpStatusCode StatusCode => HttpStatusCode.NotFound;
}
