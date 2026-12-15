using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace IoTPlatform.Infrastructure.Persistence;

/// <summary>
/// Stores a DateTime unchanged and marks it as UTC when it is read back (see <see cref="IoTPlatformDbContext"/>).
/// The domain only accepts UTC times, so nothing is converted on the way in.
/// </summary>
public sealed class UtcDateTimeConverter : ValueConverter<DateTime, DateTime>
{
    public UtcDateTimeConverter()
        : base(
            value => value,
            value => DateTime.SpecifyKind(value, DateTimeKind.Utc))
    {
    }
}
