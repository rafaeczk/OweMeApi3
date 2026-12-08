using OweMe.Shared.Abstractions.Errors;

namespace OweMe.Modules.Accounts.Core.Exceptions;

internal class AccountNotFoundException() : BaseException("Account not found")
{
}
