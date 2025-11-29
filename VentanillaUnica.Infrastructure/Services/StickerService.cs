using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using ZXing;
using ZXing.Common;
using System.Drawing;
using VentanillaUnica.Application.Interfaces;
using VentanillaUnica.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace VentanillaUnica.Infrastructure.Services;

public class StickerService : IStickerService {
    private readonly VentanillaDbContext _context;

    public StickerService(VentanillaDbContext context) {
        _context = context;
        QuestPDF.Settings.License = LicenseType.Community;
    }

    public async Task GenerarStickerAsync(long radicadoId) {
        var radicado = await _context.RadicadosEntrantes
            .Include(r => r.DependenciaAsignada)
            .FirstOrDefaultAsync(r => r.Id == radicadoId);

        if (radicado == null) return;

        var barcodeImage = GenerateBarcode(radicado.Codigo);

        Document.Create(container => {
            container.Page(page => {
                page.Size(new PageSize(100, 30, Unit.Millimetre));
                page.Margin(2, Unit.Millimetre);

                page.Content().Row(row => {
                    // Left: Logo
                    row.RelativeItem(2).Column(col => {
                        // Assuming logo placeholder or text if image not available
                        col.Item().Text("LOGO").FontSize(10).Bold();
                    });

                    // Center: Info
                    row.RelativeItem(5).Column(col => {
                        col.Item().Text("ENTIDAD GUBERNAMENTAL").FontSize(7).Bold();
                        col.Item().Text($"Radicado: {radicado.Codigo}").FontSize(8).Bold();
                        col.Item().Text($"Fecha: {radicado.FechaRecepcion:yyyy-MM-dd HH:mm}").FontSize(6);
                        col.Item().Text($"Asunto: {radicado.Asunto.Substring(0, Math.Min(radicado.Asunto.Length, 30))}...").FontSize(6);
                    });

                    // Right: Barcode
                    row.RelativeItem(3).Column(col => {
                        col.Item().Image(barcodeImage);
                    });
                });
            });
        }).GeneratePdf(Path.Combine("temp_stickers", $"{radicado.Codigo}.pdf")); // Usually stored or sent to printer
    }

    private byte[] GenerateBarcode(string text) {
        var writer = new ZXing.BarcodeWriterPixelData {
            Format = BarcodeFormat.CODE_128,
            Options = new EncodingOptions {
                Height = 50,
                Width = 150,
                Margin = 0
            }
        };
        var pixelData = writer.Write(text);

        // Convert PixelData to Byte Array (Bitmap)
        using (var bitmap = new System.Drawing.Bitmap(pixelData.Width, pixelData.Height, System.Drawing.Imaging.PixelFormat.Format32bppRgb)) {
            var bitmapData = bitmap.LockBits(new System.Drawing.Rectangle(0, 0, pixelData.Width, pixelData.Height), System.Drawing.Imaging.ImageLockMode.WriteOnly, System.Drawing.Imaging.PixelFormat.Format32bppRgb);
            try {
                System.Runtime.InteropServices.Marshal.Copy(pixelData.Pixels, 0, bitmapData.Scan0, pixelData.Pixels.Length);
            } finally {
                bitmap.UnlockBits(bitmapData);
            }

            using (var ms = new MemoryStream()) {
                bitmap.Save(ms, System.Drawing.Imaging.ImageFormat.Png);
                return ms.ToArray();
            }
        }
    }
}
