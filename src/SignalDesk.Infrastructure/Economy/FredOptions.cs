namespace SignalDesk.Infrastructure.Economy;

public sealed class FredOptions
{
    public const string SectionName = "Fred";

    /// <summary>
    /// FRED API key from https://fred.stlouisfed.org/docs/api/api_key.html — must be a
    /// 32-character alphanumeric string (lowercase). Uppercase or stray spaces in config are normalized at runtime.
    /// </summary>
    public string ApiKey { get; set; } = "";
}
