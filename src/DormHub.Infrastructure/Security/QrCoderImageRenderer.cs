using DormHub.Application.Abstractions;
using QRCoder;

namespace DormHub.Infrastructure.Security;

/// <summary>Renders QR token payloads as PNG images using QRCoder.</summary>
public class QrCoderImageRenderer : IQrImageRenderer
{
    public byte[] RenderPng(string content)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(content);
        using var generator = new QRCodeGenerator();
        using var data = generator.CreateQrCode(content, QRCodeGenerator.ECCLevel.Q);
        return new PngByteQRCode(data).GetGraphic(10);
    }
}
