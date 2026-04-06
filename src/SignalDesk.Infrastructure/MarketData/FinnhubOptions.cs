namespace SignalDesk.Infrastructure.MarketData;

public sealed class FinnhubOptions
{
    public const string SectionName = "Finnhub";

    /// <summary>Finnhub API key from https://finnhub.io/register</summary>
    public string ApiKey { get; set; } = "";
}
