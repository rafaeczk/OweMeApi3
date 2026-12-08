using OweMe.Shared.Abstractions.Time;

namespace OweMe.Shared.Infrastructure.Time;

public class Clock : IClock
{
    public DateTime UtcNow() => DateTime.UtcNow;
}
