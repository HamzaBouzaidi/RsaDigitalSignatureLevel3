using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;

namespace RsaSignatureShared;

public static class TcpJsonTransport
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    public static async Task SendAsync(string host, int port, SignaturePacket packet, CancellationToken cancellationToken = default)
    {
        using TcpClient client = new();
        await client.ConnectAsync(host, port, cancellationToken);

        string json = JsonSerializer.Serialize(packet, JsonOptions);
        byte[] payload = Encoding.UTF8.GetBytes(json);
        byte[] lengthPrefix = BitConverter.GetBytes(IPAddress.HostToNetworkOrder(payload.Length));

        NetworkStream stream = client.GetStream();
        await stream.WriteAsync(lengthPrefix, cancellationToken);
        await stream.WriteAsync(payload, cancellationToken);
        await stream.FlushAsync(cancellationToken);
    }

    public static async Task<SignaturePacket> ReceiveAsync(TcpListener listener, CancellationToken cancellationToken = default)
    {
        using TcpClient client = await listener.AcceptTcpClientAsync(cancellationToken);
        NetworkStream stream = client.GetStream();

        byte[] lengthPrefix = await ReadExactlyAsync(stream, sizeof(int), cancellationToken);
        int payloadLength = IPAddress.NetworkToHostOrder(BitConverter.ToInt32(lengthPrefix));

        if (payloadLength <= 0 || payloadLength > 1024 * 1024)
        {
            throw new InvalidDataException("The received JSON packet length is invalid.");
        }

        byte[] payload = await ReadExactlyAsync(stream, payloadLength, cancellationToken);
        string json = Encoding.UTF8.GetString(payload);

        return JsonSerializer.Deserialize<SignaturePacket>(json)
            ?? throw new InvalidDataException("The received JSON packet was empty.");
    }

    public static TcpListener StartListener(int port)
    {
        TcpListener listener = new(IPAddress.Loopback, port);
        listener.Start();

        return listener;
    }

    private static async Task<byte[]> ReadExactlyAsync(NetworkStream stream, int count, CancellationToken cancellationToken)
    {
        byte[] buffer = new byte[count];
        int offset = 0;

        while (offset < count)
        {
            int read = await stream.ReadAsync(buffer.AsMemory(offset, count - offset), cancellationToken);

            if (read == 0)
            {
                throw new EndOfStreamException("The socket closed before the full packet arrived.");
            }

            offset += read;
        }

        return buffer;
    }
}
