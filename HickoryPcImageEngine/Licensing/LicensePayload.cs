using System;
using System.Text.Json.Serialization;

namespace HickoryPc.ImageEngine.Licensing
{
    public sealed class LicensePayload
    {
        [JsonPropertyName("licenseId")] public string LicenseId { get; set; } = string.Empty;
        [JsonPropertyName("customer")] public string Customer { get; set; } = string.Empty;
        [JsonPropertyName("expiryUtc")] public DateTime ExpiryUtc { get; set; }
        [JsonPropertyName("features")] public string[] Features { get; set; } = Array.Empty<string>();
        [JsonPropertyName("machineId")] public string MachineId { get; set; } = string.Empty; // SHA256 of HW ID
    }
}
