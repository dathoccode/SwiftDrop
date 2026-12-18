using SwiftDrop.SharedKernel.Time;

namespace SwiftDrop.Api.Infrastructure;

internal sealed class SystemDateTimeProvider : IDateTimeProvider
{
    public DateTime UtcNow => DateTime.UtcNow;
}