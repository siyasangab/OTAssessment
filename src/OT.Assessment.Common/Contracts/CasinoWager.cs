using System.Text.Json.Serialization;

namespace OT.Assessment.Common.Contracts;

public class CasinoWager
{
    [JsonPropertyName("wagerId")]
    public required string WagerId { get; set; }

    [JsonPropertyName("theme")]
    public required string Theme { get; set; }

    [JsonPropertyName("provider")]
    public required string Provider { get; set; }

    [JsonPropertyName("gameName")]
    public required string GameName { get; set; }

    [JsonPropertyName("transactionId")]
    public required string TransactionId { get; set; }

    [JsonPropertyName("brandId")]
    public required string BrandId { get; set; }

    [JsonPropertyName("accountId")]
    public required string AccountId { get; set; }

    [JsonPropertyName("Username")]
    public required string Username { get; set; }

    [JsonPropertyName("externalReferenceId")]
    public required string ExternalReferenceId { get; set; }

    [JsonPropertyName("transactionTypeId")]
    public required string TransactionTypeId { get; set; }

    [JsonPropertyName("amount")]
    public required double Amount { get; set; }

    [JsonPropertyName("createdDateTime")]
    public required DateTime CreatedDateTime { get; set; }

    [JsonPropertyName("numberOfBets")]
    public required int NumberOfBets { get; set; }

    [JsonPropertyName("countryCode")]
    public required string CountryCode { get; set; }

    [JsonPropertyName("sessionData")]
    public required string SessionData { get; set; }

    [JsonPropertyName("Duration")]
    public required long Duration { get; set; }
}