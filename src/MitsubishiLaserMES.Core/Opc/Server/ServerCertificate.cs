using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using Opc.Ua;

namespace MitsubishiLaserMES.Core.Opc.Server
{
    /// <summary>模擬器 OPC Server 的自簽憑證。沒有憑證時，Server 無法建立任何 Session。</summary>
    internal static class ServerCertificate
    {
        public static void EnsureExists(string storePath, string subjectName, string applicationUri)
        {
            string certs = Path.Combine(storePath, "certs");
            string keys = Path.Combine(storePath, "private");
            Directory.CreateDirectory(certs);
            Directory.CreateDirectory(keys);
            if (Directory.GetFiles(certs, "*.der").Any(IsStillValid)) return;

            using var rsa = RSA.Create(2048);
            var request = new CertificateRequest("CN=" + subjectName, rsa, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
            var names = new SubjectAlternativeNameBuilder();
            names.AddUri(new Uri(applicationUri));
            names.AddDnsName(Utils.GetHostName());
            names.AddIpAddress(IPAddress.Loopback);
            request.CertificateExtensions.Add(names.Build());
            request.CertificateExtensions.Add(new X509BasicConstraintsExtension(false, false, 0, true));
            request.CertificateExtensions.Add(new X509KeyUsageExtension(
                X509KeyUsageFlags.DigitalSignature | X509KeyUsageFlags.NonRepudiation | X509KeyUsageFlags.KeyEncipherment
                | X509KeyUsageFlags.DataEncipherment | X509KeyUsageFlags.KeyCertSign, true));

            using X509Certificate2 certificate = request.CreateSelfSigned(DateTimeOffset.Now.AddDays(-1), DateTimeOffset.Now.AddYears(5));
            string name = subjectName + " [" + certificate.Thumbprint + "]";
            File.WriteAllBytes(Path.Combine(keys, name + ".pfx"), certificate.Export(X509ContentType.Pfx));
            File.WriteAllBytes(Path.Combine(certs, name + ".der"), certificate.Export(X509ContentType.Cert));
        }

        private static bool IsStillValid(string path)
        {
            try
            {
                using var certificate = new X509Certificate2(path);
                return certificate.NotAfter > DateTime.Now.AddDays(1);
            }
            catch (CryptographicException)
            {
                return false;
            }
        }
    }
}
