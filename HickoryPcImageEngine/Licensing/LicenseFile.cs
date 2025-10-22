using System.Text.Json.Serialization;

namespace HickoryPc.ImageEngine.Licensing
{
    public sealed class LicenseFile
    {
        [JsonPropertyName("payload")] public string PayloadBase64 { get; set; } = string.Empty; // UTF8 JSON -> Base64Url
        [JsonPropertyName("signature")] public string SignatureBase64 { get; set; } = string.Empty; // RSA-SHA256 over payload
    }
}
