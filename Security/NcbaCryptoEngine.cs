using System;
using System.Security.Cryptography;
using System.Text;
using NCBA.API.Infrastructure;

namespace NCBA.API.Security
{
    public static class NcbaCryptoEngine
    {
        public static bool VerifyTransactionIntegrity(NcbaXmlPayload req, string secretKey)
        {
            // 1. Precise concatenation mapping ordered exactly as mandated by Page 12 of NCBA Bank's official integration blueprint
            string rawConcatenatedString = string.Concat(
                secretKey,
                req.TransType ?? string.Empty,
                req.TransID ?? string.Empty,
                req.TransTime ?? string.Empty,
                req.TransAmount ?? string.Empty,
                req.AccountNr ?? string.Empty,
                req.Narrative ?? string.Empty,
                req.PhoneNr ?? string.Empty,
                req.CustomerName ?? string.Empty,
                req.Status ?? string.Empty
            );

            // 2. Compute the lowercase Hexadecimal SHA256 representation (Page 10 Blueprint)
            StringBuilder hexBuilder = new StringBuilder();
            using (SHA256 sha256 = SHA256.Create())
            {
                byte[] hashBytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(rawConcatenatedString));
                foreach (byte b in hashBytes)
                {
                    hexBuilder.Append(b.ToString("x2")); // Must be lowercase 'x2'
                }
            }

            string intermediateHexString = hexBuilder.ToString();

            // 3. Convert the resulting lowercase hex string sequence directly into a Base64 string (Page 11 Blueprint)
            byte[] hexAsciiBytes = Encoding.ASCII.GetBytes(intermediateHexString);
            string calculatedBase64Hash = Convert.ToBase64String(hexAsciiBytes);

            // 4. Case-sensitive evaluation against the signature block sent in the XML message
            return string.Equals(calculatedBase64Hash, req.HashVal, StringComparison.Ordinal);
        }
    }
}
