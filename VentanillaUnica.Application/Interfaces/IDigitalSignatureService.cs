namespace VentanillaUnica.Application.Interfaces;

public interface IDigitalSignatureService
{
    Task SignPdfAsync(string srcPath, string destPath, string reason, string location);
}
