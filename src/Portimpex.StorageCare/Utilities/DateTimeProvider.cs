namespace Portimpex.StorageCare.Utilities;

public interface IDateTimeProvider { DateTimeOffset Now { get; } }
public sealed class DateTimeProvider : IDateTimeProvider { public DateTimeOffset Now => DateTimeOffset.Now; }
