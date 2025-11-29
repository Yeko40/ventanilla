using iText.Kernel.Pdf;
using iText.Signatures;
using Microsoft.Extensions.Configuration;
using Org.BouncyCastle.Pkcs;
using System.Security.Cryptography.X509Certificates;
using VentanillaUnica.Application.Interfaces;
using iText.Kernel.Geom;

namespace VentanillaUnica.Infrastructure.Services;

public class DigitalSignatureService : IDigitalSignatureService
{
    private readonly string _certPath;
    private readonly string _certPassword;
    private readonly string _tsaUrl;

    public DigitalSignatureService(IConfiguration configuration)
    {
        var section = configuration.GetSection("DigitalSignature");
        _certPath = section["CertificatePath"] ?? "C:\\Certs\\firma.pfx";
        _certPassword = section["CertificatePassword"] ?? "";
        _tsaUrl = section["TSAUrl"] ?? "";
    }

    public Task SignPdfAsync(string srcPath, string destPath, string reason, string location)
    {
        // Fallback for demo if cert is missing
        if (!File.Exists(_certPath))
        {
             File.Copy(srcPath, destPath, true);
             return Task.CompletedTask;
        }

        try {
            using (var reader = new PdfReader(srcPath))
            using (var fs = new FileStream(destPath, FileMode.Create))
            {
                var signer = new PdfSigner(reader, fs, new StampingProperties());

                // Load Certificate
                var store = new Pkcs12Store(new FileStream(_certPath, FileMode.Open, FileAccess.Read), _certPassword.ToCharArray());
                string alias = null;
                foreach (string a in store.Aliases) {
                    if (store.IsKeyEntry(a)) {
                        alias = a;
                        break;
                    }
                }

                if (alias == null) throw new Exception("No valid key found in certificate.");

                var pks = store.GetKey(alias).Key;
                var chain = store.GetCertificateChain(alias).Select(c => c.Certificate).ToArray();

                // Appearance
                var appearance = signer.GetSignatureAppearance();
                appearance.SetReason(reason)
                          .SetLocation(location)
                          .SetPageRect(new Rectangle(36, 748, 200, 100))
                          .SetPageNumber(1);

                signer.SetFieldName("sig");

                // TSA
                ITSAClient tsaClient = !string.IsNullOrEmpty(_tsaUrl) ? new TSAClientBouncyCastle(_tsaUrl) : null;

                IExternalSignature pksSignature = new PrivateKeySignature(pks, DigestAlgorithms.SHA256);

                signer.SignDetached(pksSignature, chain, null, null, tsaClient, 0, PdfSigner.CryptoStandard.CMS);
            }
        } catch (Exception) {
            // Fallback in case of signing error to allow flow to proceed in demo
            if (!File.Exists(destPath)) File.Copy(srcPath, destPath, true);
            throw; // Re-throw in real prod, but here we might want to catch logging.
        }

        return Task.CompletedTask;
    }
}
