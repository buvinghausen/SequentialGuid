namespace SequentialGuid.Extensions;

/// <summary>
/// Provides internal extension methods for working with <see cref="long"/> tick values,
/// including conversions to <see cref="DateTime"/> and timestamp validation.
/// </summary>
static class TicksExtensions
{
	const long UnixEpochTicks = 621355968000000000L;

	extension(long value)
	{
		internal DateTime ToDateTime() =>
			new(value, DateTimeKind.Utc);

		internal bool IsDateTime =>
			value >= UnixEpochTicks &&
			value <= DateTime.UtcNow.Ticks + TimeSpan.TicksPerSecond;

		// Byte-order detection also accepts timestamps up to a day ahead of this machine's clock:
		// that is clock skew between the machine that generated the GUID and this one, while bytes
		// read in the wrong order essentially never decode into that window. Such a timestamp
		// still isn't a valid IsDateTime, so ToDateTime() returns null for it.
		internal bool IsPlausibleTimestamp =>
			value >= UnixEpochTicks &&
			value <= DateTime.UtcNow.Ticks + TimeSpan.TicksPerDay;

		internal long Rfc9562V7Ticks =>
			UnixEpochTicks + value * TimeSpan.TicksPerMillisecond;
	}
}
