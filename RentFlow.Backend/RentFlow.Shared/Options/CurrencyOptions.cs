namespace RentFlow.Shared.Options;

public sealed class CurrencyOptions
{
    public const string SectionName = "Currencies";

    /// <summary>The currency every rate is expressed in (how many units of it one unit of another currency is worth).</summary>
    public string BaseCurrency { get; set; } = "BAM";

    /// <summary>The only currencies accepted for prices, contracts and payments.</summary>
    public string[] Supported { get; set; } = [];
}