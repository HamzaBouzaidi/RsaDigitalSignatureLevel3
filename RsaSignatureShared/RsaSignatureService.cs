using System.Security.Cryptography;
using System.Text;

namespace RsaSignatureShared;

public sealed class RsaSignatureService : IDisposable
{
    private readonly RSA rsa;

    public RsaSignatureService()
    {
        rsa = RSA.Create(2048);
    }

    public string SignMessage(string message)
    {
        byte[] data = Encoding.UTF8.GetBytes(message);
        byte[] signature = rsa.SignData(data, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);

        return Convert.ToBase64String(signature);
    }

    public string ExportPublicKey()
    {
        byte[] publicKey = rsa.ExportSubjectPublicKeyInfo();

        return Convert.ToBase64String(publicKey);
    }

    public SignaturePacket CreatePacket(string message)
    {
        return new SignaturePacket
        {
            Message = message,
            SignatureBase64 = SignMessage(message),
            PublicKeyBase64 = ExportPublicKey(),
            CreatedAt = DateTimeOffset.Now
        };
    }

    public static bool VerifyPacket(SignaturePacket packet, out string error)
    {
        error = string.Empty;

        try
        {
            byte[] data = Encoding.UTF8.GetBytes(packet.Message);
            byte[] signature = Convert.FromBase64String(packet.SignatureBase64);
            byte[] publicKey = Convert.FromBase64String(packet.PublicKeyBase64);

            using RSA verifier = RSA.Create();
            verifier.ImportSubjectPublicKeyInfo(publicKey, out _);

            return verifier.VerifyData(data, signature, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        }
        catch (Exception ex) when (ex is FormatException or CryptographicException or ArgumentException)
        {
            error = ex.Message;
            return false;
        }
    }

    public void Dispose()
    {
        rsa.Dispose();
    }
}
