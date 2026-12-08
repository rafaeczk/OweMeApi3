using OweMe.Shared.Abstractions.Errors;

namespace OweMe.Modules.Accounts.Core.Exceptions;

public class EmailInUseException() : BaseException("Email in use")
{
}
