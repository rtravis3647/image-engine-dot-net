using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
namespace HickoryPC.ImageEngine.Licensing
{
    public static class RsaPem
    {
        public static RSA LoadPrivate(string pem)
        {
            return RsaPemLoader.LoadRsaFromPem(pem);
        }
        public static RSA LoadPublic(string pem)
        {
            return RsaPemLoader.LoadRsaPublicKey(pem);
        }
    }
}
