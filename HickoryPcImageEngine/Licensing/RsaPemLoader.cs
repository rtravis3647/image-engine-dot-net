using System.Security.Cryptography;
using Org.BouncyCastle.Crypto.Parameters;
using Org.BouncyCastle.OpenSsl;
using Org.BouncyCastle.Security;
using System.IO;
using Org.BouncyCastle.Crypto;

namespace HickoryPC.ImageEngine.Licensing
{
    public static class RsaPemLoader
    {
        public static RSA LoadRsaFromPem(string pem)
        {
            PemReader pr = new PemReader(new StringReader(pem));
            object keyObject = pr.ReadObject();

            if (keyObject is AsymmetricCipherKeyPair keyPair)
            {
                return DotNetUtilities.ToRSA((RsaPrivateCrtKeyParameters)keyPair.Private);
            }
            else if (keyObject is RsaPrivateCrtKeyParameters privateKey)
            {
                return DotNetUtilities.ToRSA(privateKey);
            }

            throw new CryptographicException("Unsupported PEM format");
        }

        public static RSA LoadRsaPublicKey(string pem)
        {
            using (var reader = new StringReader(pem))
            {
                var pemReader = new PemReader(reader);
                var keyObject = pemReader.ReadObject();

                if (keyObject is RsaKeyParameters rsaKeyParams)
                {
                    // Convert BouncyCastle key to .NET RSA
                    return DotNetUtilities.ToRSA(rsaKeyParams);
                }

                throw new CryptographicException("Unsupported PEM format or not a public RSA key.");
            }
        }
    }
}

