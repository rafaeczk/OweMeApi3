using OweMe.Shared.Abstractions.Errors;
using System.Net;

namespace OweMe.Modules.Accounts.Core.Exceptions;

public class InvalidCredentialsException() : BaseException("Invalid credentials")
{
    public override HttpStatusCode StatusCode => HttpStatusCode.Unauthorized;
}
