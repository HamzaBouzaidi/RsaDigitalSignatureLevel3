namespace RsaProxyApp;

using System.Net.Sockets;
using RsaSignatureShared;

public partial class Form1 : Form
{
    private const int ListenPort = 5001;
    private const string VerifierHost = "127.0.0.1";
    private const int VerifierPort = 5002;

    private CancellationTokenSource listenerCancellation = new();
    private SignaturePacket? currentPacket;
    private TextBox messageTextBox = null!;
    private TextBox signatureTextBox = null!;
    private TextBox publicKeyTextBox = null!;
    private Label statusLabel = null!;

    public Form1()
    {
        InitializeComponent();
        BuildInterface();
        StartListening();
    }

    private void BuildInterface()
    {
        Text = "Application 2 - Tampering Proxy";
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(900, 700);
        Size = new Size(980, 760);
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
            RowCount = 8
        };
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 110));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 180));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        root.Controls.Add(Header("Received message from Application 1"), 0, 0);

        messageTextBox = MultilineTextBox("Message arrives here");
        messageTextBox.ReadOnly = true;
        root.Controls.Add(messageTextBox, 0, 1);

        root.Controls.Add(Header("Signature to forward (edit this to simulate tampering)"), 0, 2);

        signatureTextBox = MultilineTextBox("Signature arrives here and can be modified");
        root.Controls.Add(signatureTextBox, 0, 3);

        root.Controls.Add(Header("Public key forwarded unchanged"), 0, 4);

        publicKeyTextBox = MultilineTextBox("Public key arrives here");
        publicKeyTextBox.ReadOnly = true;
        root.Controls.Add(publicKeyTextBox, 0, 5);

        FlowLayoutPanel buttons = new()
        {
            AutoSize = true,
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight
        };

        Button tamperButton = new()
        {
            Text = "Tamper signature",
            AutoSize = true,
            Padding = new Padding(12, 8, 12, 8)
        };
        tamperButton.Click += (_, _) =>
        {
            if (signatureTextBox.TextLength == 0)
            {
                SetStatus("No signature to tamper with yet.", Color.DarkRed);
                return;
            }

            char replacement = signatureTextBox.Text[^1] == 'A' ? 'B' : 'A';
            signatureTextBox.Text = signatureTextBox.Text[..^1] + replacement;
            SetStatus("Signature changed manually. Forward it to Application 3 to see verification fail.", Color.DarkOrange);
        };

        Button forwardButton = new()
        {
            Text = "Forward to Application 3",
            AutoSize = true,
            Padding = new Padding(12, 8, 12, 8)
        };
        forwardButton.Click += ForwardButton_Click;

        buttons.Controls.Add(tamperButton);
        buttons.Controls.Add(forwardButton);
        root.Controls.Add(buttons, 0, 6);

        statusLabel = new Label
        {
            AutoSize = true,
            Font = new Font(Font.FontFamily, 10, FontStyle.Bold),
            ForeColor = Color.DarkSlateGray,
            Padding = new Padding(0, 8, 0, 0),
            Text = $"Listening on 127.0.0.1:{ListenPort}. Start Application 1 and send a signed message."
        };
        root.Controls.Add(statusLabel, 0, 7);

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

    private async void ForwardButton_Click(object? sender, EventArgs e)
    {
        if (currentPacket is null)
        {
            SetStatus("No packet has been received yet.", Color.DarkRed);
            return;
        }

        try
        {
            SignaturePacket forwardedPacket = new()
            {
                Message = currentPacket.Message,
                SignatureBase64 = signatureTextBox.Text.Trim(),
                PublicKeyBase64 = currentPacket.PublicKeyBase64,
                SenderName = currentPacket.SenderName,
                CreatedAt = currentPacket.CreatedAt
            };

            await TcpJsonTransport.SendAsync(VerifierHost, VerifierPort, forwardedPacket);
            SetStatus($"Forwarded packet to Application 3 on {VerifierHost}:{VerifierPort}.", Color.DarkGreen);
        }
        catch (Exception ex)
        {
            SetStatus($"Forward failed: {ex.Message}", Color.DarkRed);
        }
    }

    private void LoadPacket(SignaturePacket packet)
    {
        currentPacket = packet;
        messageTextBox.Text = packet.Message;
        signatureTextBox.Text = packet.SignatureBase64;
        publicKeyTextBox.Text = packet.PublicKeyBase64;
        SetStatus("Packet received. You can forward it unchanged or edit the signature first.", Color.DarkBlue);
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
