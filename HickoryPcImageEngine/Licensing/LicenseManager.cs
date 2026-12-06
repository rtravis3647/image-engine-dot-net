using Emgu.CV;
using HickoryPC.ImageEngine.Licensing;
using System;
using System.IO;
using System.Net.Http;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace HickoryPc.ImageEngine.Licensing
{
    public static class LicenseManager
    {

        // Embed your PUBLIC key here (SubjectPublicKeyInfo PEM)
        private const string PublicKeyPem = @"-----BEGIN PUBLIC KEY-----
MIIBojANBgkqhkiG9w0BAQEFAAOCAY8AMIIBigKCAYEA48k+VbTfbyNX4PY928yw
HhZUwbC9tB1aiAvTM0WmV10yUmTsOsCeWBLSjguOlyTARjpgFCZUo2R1cpngAdtu
Qur9T8qNgOXi8jviSpfQ0DrkDIXeKmyyWOUA4VBkgtzfMUI/edwnxjuqElGrERYZ
cj9oo8fKoUCpJCAZeRMBk42ddlHqakncE91G5pCuHx/LYljv1Jph9hQXuVV5Yujc
n8sP9vwqGwxK4tgzEcTc+zzv0DGrc+9wGMKXgFuttrnHgBpIuaA7jrokDXm3naLx
RqQVQ1ZLFuc/GGim0wTcjtYFtc0pK1CBQFsXs7Zj+KbdNs2Wdq4AD1DrAaFZiXH4
1n3Muu8IR6DSBLoQJcz6TuJUyMdxBGfvLGRk1DFCSL/sJkRxBF1EaitfguOTF+OL
hS/slyWD1gCpv0QRqVB0CCBksMh5W6upBmhsmdTplqJloHI7HQJxjRjY/wxJEnPl
EUzNqTxdKXKsntlO6ELEu43Znwo/2/CH8WDJ8iRZmjP9AgMBAAE=
-----END PUBLIC KEY-----";

        private static readonly string AppDataPath = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        private static readonly string CachePath = Path.Combine(AppDataPath, "HickoryPc", "ImageEngine", "lic_cache.json");
        private static readonly TimeSpan DefaultNextCheck = TimeSpan.FromHours(72);
        private static readonly TimeSpan MaxGrace = TimeSpan.FromDays(7);

        private static DateTime _nextCheckUtc = DateTime.MinValue;
        private static bool _initialized = false;
        private static object _lock = new object();
        private static readonly Serilog.ILogger _logger = Serilog.Log.ForContext(typeof(LicenseManager));

        public static void Initialize(string licenseFilePath,string machineId, string licenseServer)
        {
            lock (_lock)
            {
                if (_initialized) return;

                var licenseText = File.ReadAllText(licenseFilePath);
                var lic = JsonSerializer.Deserialize<LicenseFile>(licenseText) ?? throw new UnauthorizedAccessException("Malformed license");

                // Local signature + payload checks
                var payload = VerifyAndGetPayload(lic);
                if (payload.ExpiryUtc < DateTime.UtcNow) throw new UnauthorizedAccessException("License expired");

                // HW binding
                if (!string.Equals(machineId, payload.MachineId, StringComparison.Ordinal))
                    throw new UnauthorizedAccessException("License not valid for this machine");

                // Load cache for next check / grace
                var (cachedNext, lastOkUtc) = ReadCacheSafe();
                _nextCheckUtc = cachedNext != DateTime.MinValue ? cachedNext : DateTime.UtcNow;
                var graceExpiry = lastOkUtc != DateTime.MinValue ? lastOkUtc + MaxGrace : DateTime.UtcNow + MaxGrace;

                if (DateTime.UtcNow > _nextCheckUtc)
                {
                    // Kick off background server check (don’t block Initialize)
                    _ = Task.Run(() => ValidateWithServerAsync(licenseServer, licenseText, graceExpiry));
                }

                _initialized = true;
            }
        }

        public static void Demand()
        {
            if (!_initialized)
                throw new InvalidOperationException("LicenseManager not initialized");

            if (DateTime.UtcNow > _nextCheckUtc)
                throw new UnauthorizedAccessException("License validation overdue — please reconnect to the internet");
        }

        private static LicensePayload VerifyAndGetPayload(LicenseFile lic)
        {
            using (var rsa = RsaPem.LoadPublic(PublicKeyPem))
            {
                var payloadBytes = Encoding.UTF8.GetBytes(lic.PayloadBase64);
                var sig = Base64Url.Decode(lic.SignatureBase64);
                if (!rsa.VerifyData(payloadBytes, sig, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1))
                    throw new UnauthorizedAccessException("Invalid license signature");

                var payloadJson = Encoding.UTF8.GetString(Base64Url.Decode(lic.PayloadBase64));
                return JsonSerializer.Deserialize<LicensePayload>(payloadJson) ?? throw new UnauthorizedAccessException("Malformed payload");
            }
            
        }

        private static string ComputeMachineId()
        {
            using (var sha = SHA256.Create())
            {
                // Combine machine name and OS version as string
                string input = Environment.MachineName + Environment.OSVersion.ToString();

                // Compute hash
                byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(input));

                // Convert bytes to hex string (since Convert.ToHexString is .NET 5+)
                StringBuilder sb = new StringBuilder();
                foreach (byte b in hash)
                    sb.Append(b.ToString("X2")); // uppercase hex

                return sb.ToString();
            }
        }

        private static (DateTime NextCheckUtc, DateTime LastOkUtc) ReadCacheSafe()
        {
            try
            {
                if (File.Exists(CachePath))
                {
                    var json = File.ReadAllText(CachePath);
                    var cache = JsonSerializer.Deserialize<CacheModel>(json);
                    if (cache != null)
                        return (cache.NextCheckUtc, cache.LastOkUtc);
                }
            }
            catch(Exception ex)
            {
                _logger.Error(ex,$"Error in ReadCacheSafe:{ex.Message}");
            }
            return (DateTime.MinValue, DateTime.MinValue);
        }

        private static void WriteCache(DateTime nextCheckUtc, DateTime lastOkUtc)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(CachePath));
                var cache = new CacheModel { NextCheckUtc = nextCheckUtc, LastOkUtc = lastOkUtc };
                File.WriteAllText(CachePath, JsonSerializer.Serialize(cache));
            }
            catch
            {

            }
        }

        private static async Task ValidateWithServerAsync(string licenseServer, string licenseJson, DateTime graceExpiry)
        {
            try
            {
                using (var http = new HttpClient { Timeout = TimeSpan.FromSeconds(10) })
                {
                    var baseUri = new Uri(licenseServer);
                    var validateUri = new Uri(baseUri, "/api/validate");
                    var res = await http.PostAsync(validateUri, new StringContent(licenseJson, Encoding.UTF8, "application/json"));
                    if (!res.IsSuccessStatusCode) return;

                    var body = await res.Content.ReadAsStringAsync();
                    var serverResp = JsonSerializer.Deserialize<ServerResponse>(body);
                    if (serverResp?.status == "valid")
                    {
                        _nextCheckUtc = DateTime.UtcNow.AddHours(serverResp.nextCheckInHours);
                        WriteCache(_nextCheckUtc, DateTime.UtcNow);
                    }
                    else if (serverResp?.status == "expired" || serverResp?.status == "revoked")
                    {
                        throw new UnauthorizedAccessException(serverResp.message ?? "License invalid");
                    }
                    else
                    {
                        if (DateTime.UtcNow > graceExpiry)
                            throw new UnauthorizedAccessException("License grace period expired");
                    }
                }
            }
            catch (Exception ex)
            {
                
                // Network fail: allow within grace period
                if (DateTime.UtcNow > graceExpiry)
                    throw new UnauthorizedAccessException("Unable to validate license and grace period expired");
            }
        }

        private sealed class CacheModel
        {
            public DateTime NextCheckUtc { get; set; }
            public DateTime LastOkUtc { get; set; }
        }

        private sealed class ServerResponse
        {
            public string status { get; set; } = string.Empty;
            public int nextCheckInHours { get; set; }
            public string message { get; set; }
        }
    }
}

