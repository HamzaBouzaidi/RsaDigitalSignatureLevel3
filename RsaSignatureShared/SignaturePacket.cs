namespace RsaSignatureShared;

public sealed class SignaturePacket
{
    public string Message { get; set; } = string.Empty;

    public string SignatureBase64 { get; set; } = string.Empty;

    public string PublicKeyBase64 { get; set; } = string.Empty;

    public string SenderName { get; set; } = "Application 1";

    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.Now;
}
