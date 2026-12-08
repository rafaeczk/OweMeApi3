using OweMe.Shared.Abstractions.Errors;

namespace OweMe.Modules.Accounts.Core.Exceptions;

public class InvalidPasswordException(string message) : BaseException(message)
{
}
