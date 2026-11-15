using System.Text.Json.Serialization;

namespace Fixora.Support;

public class MaterialItem
{
    [JsonPropertyName("name")]
    public string Name { get; set; } = "";

    [JsonPropertyName("qty")]
    public int Qty { get; set; } = 1;

    [JsonPropertyName("amount")]
    public double Amount { get; set; }
}
