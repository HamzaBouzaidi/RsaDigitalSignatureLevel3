namespace RsaVerifierApp;

using System.Net.Sockets;
using RsaSignatureShared;

public partial class Form1 : Form
{
    private const int ListenPort = 5002;

    private CancellationTokenSource listenerCancellation = new();
    private SignaturePacket? currentPacket;
    private TextBox messageTextBox = null!;
    private TextBox signatureTextBox = null!;
    private TextBox publicKeyTextBox = null!;
    private Label resultLabel = null!;
    private Label statusLabel = null!;

    public Form1()
    {
        InitializeComponent();
        BuildInterface();
        StartListening();
    }

    private void BuildInterface()
    {
        Text = "Application 3 - RSA Signature Verification";
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(900, 740);
        Size = new Size(980, 800);
        FormClosed += (_, _) =>
        {
            listenerCancellation.Cancel();
            listenerCancellation.Dispose();
        };

        TableLayoutPanel root = new()
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(16),
            ColumnCount = 1,
            RowCount = 10
        };
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 100));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 150));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        root.Controls.Add(Header("Received message"), 0, 0);

        messageTextBox = MultilineTextBox("Message arrives here");
        messageTextBox.ReadOnly = true;
        root.Controls.Add(messageTextBox, 0, 1);

        root.Controls.Add(Header("Received signature (Base64)"), 0, 2);

        signatureTextBox = MultilineTextBox("Signature arrives here");
        signatureTextBox.ReadOnly = true;
        root.Controls.Add(signatureTextBox, 0, 3);

        root.Controls.Add(Header("Received RSA public key (Base64)"), 0, 4);

        publicKeyTextBox = MultilineTextBox("Public key arrives here");
        publicKeyTextBox.ReadOnly = true;
        root.Controls.Add(publicKeyTextBox, 0, 5);

        Button verifyButton = new()
        {
            Text = "Verify current packet again",
            AutoSize = true,
            Padding = new Padding(12, 8, 12, 8)
        };
        verifyButton.Click += (_, _) => VerifyCurrentPacket();
        root.Controls.Add(verifyButton, 0, 6);

        resultLabel = new Label
        {
            AutoSize = true,
            Font = new Font(Font.FontFamily, 18, FontStyle.Bold),
            Padding = new Padding(0, 12, 0, 4),
            Text = "Waiting for packet..."
        };
        root.Controls.Add(resultLabel, 0, 7);

        statusLabel = new Label
        {
            AutoSize = true,
            Font = new Font(Font.FontFamily, 10, FontStyle.Bold),
            ForeColor = Color.DarkSlateGray,
            Padding = new Padding(0, 8, 0, 0),
            Text = $"Listening on 127.0.0.1:{ListenPort}. Start Application 2 and forward a packet."
        };
        root.Controls.Add(statusLabel, 0, 8);

        Label explanation = new()
        {
            AutoSize = true,
            MaximumSize = new Size(900, 0),
            Padding = new Padding(0, 10, 0, 0),
            Text = "Verification recomputes the SHA-256 hash of the message and checks that the RSA signature matches that hash using the sender public key."
        };
        root.Controls.Add(explanation, 0, 9);

        Controls.Add(root);
    }

    private void StartListening()
    {
        Task.Run(async () =>
        {
            using var listener = TcpJsonTransport.StartListener(ListenPort);

            while (!listenerCancellation.IsCancellationRequested)
            {
                try
                {
                    SignaturePacket packet = await TcpJsonTransport.ReceiveAsync(listener, listenerCancellation.Token);
                    BeginInvoke(() => LoadPacket(packet));
                }
                catch (OperationCanceledException)
                {
                    break;
                }
                catch (SocketException) when (listenerCancellation.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception ex)
                {
                    BeginInvoke(() => SetStatus($"Receive failed: {ex.Message}", Color.DarkRed));
                }
            }
        }, listenerCancellation.Token);
    }

    private void LoadPacket(SignaturePacket packet)
    {
        currentPacket = packet;
        messageTextBox.Text = packet.Message;
        signatureTextBox.Text = packet.SignatureBase64;
        publicKeyTextBox.Text = packet.PublicKeyBase64;
        VerifyCurrentPacket();
    }

    private void VerifyCurrentPacket()
    {
        if (currentPacket is null)
        {
            SetStatus("No packet has been received yet.", Color.DarkRed);
            return;
        }

        bool valid = RsaSignatureService.VerifyPacket(currentPacket, out string error);

        if (valid)
        {
            resultLabel.Text = "VALID: signature matches the message.";
            resultLabel.ForeColor = Color.DarkGreen;
            SetStatus("The message was not changed and the signature belongs to the included public key.", Color.DarkGreen);
        }
        else
        {
            resultLabel.Text = "INVALID: signature was tampered with or does not match.";
            resultLabel.ForeColor = Color.DarkRed;
            SetStatus(string.IsNullOrWhiteSpace(error) ? "The signature check failed." : $"The signature check failed: {error}", Color.DarkRed);
        }
    }

    private static Label Header(string text)
    {
        return new Label
        {
            Text = text,
            AutoSize = true,
            Font = new Font("Segoe UI", 11, FontStyle.Bold),
            Padding = new Padding(0, 8, 0, 4)
        };
    }

    private static TextBox MultilineTextBox(string placeholder)
    {
        return new TextBox
        {
            Dock = DockStyle.Fill,
            Multiline = true,
            ScrollBars = ScrollBars.Vertical,
            Font = new Font("Consolas", 10),
            PlaceholderText = placeholder
        };
    }

    private void SetStatus(string text, Color color)
    {
        statusLabel.Text = text;
        statusLabel.ForeColor = color;
    }
}
