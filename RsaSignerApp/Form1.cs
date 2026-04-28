namespace RsaSignerApp;

using RsaSignatureShared;

public partial class Form1 : Form
{
    private const string ProxyHost = "127.0.0.1";
    private const int ProxyPort = 5001;

    private RsaSignatureService signatureService = new();
    private TextBox messageTextBox = null!;
    private TextBox signatureTextBox = null!;
    private TextBox publicKeyTextBox = null!;
    private Label statusLabel = null!;

    public Form1()
    {
        InitializeComponent();
        BuildInterface();
    }

    private void BuildInterface()
    {
        Text = "Application 1 - RSA Signing & Sending";
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(900, 650);
        Size = new Size(980, 720);
        FormClosed += (_, _) => signatureService.Dispose();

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
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 150));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        root.Controls.Add(Header("Application 1 - Sign message and send to proxy"), 0, 0);

        messageTextBox = MultilineTextBox("Type the message here");
        messageTextBox.Text = "Hello from Application 1. This message is protected by an RSA digital signature.";
        root.Controls.Add(messageTextBox, 0, 1);

        root.Controls.Add(Header("Generated digital signature (Base64)"), 0, 2);

        signatureTextBox = MultilineTextBox("The RSA signature appears here after sending");
        signatureTextBox.ReadOnly = true;
        root.Controls.Add(signatureTextBox, 0, 3);

        root.Controls.Add(Header("RSA public key sent with the message (Base64)"), 0, 4);

        publicKeyTextBox = MultilineTextBox("The public key appears here");
        publicKeyTextBox.ReadOnly = true;
        root.Controls.Add(publicKeyTextBox, 0, 5);

        FlowLayoutPanel buttons = new()
        {
            AutoSize = true,
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight
        };

        Button sendButton = new()
        {
            Text = "Sign and send to Application 2",
            AutoSize = true,
            Padding = new Padding(12, 8, 12, 8)
        };
        sendButton.Click += SignAndSendButton_Click;

        Button regenerateButton = new()
        {
            Text = "Generate new RSA key pair",
            AutoSize = true,
            Padding = new Padding(12, 8, 12, 8)
        };
        regenerateButton.Click += (_, _) =>
        {
            signatureService.Dispose();
            signatureService = new RsaSignatureService();
            signatureTextBox.Clear();
            publicKeyTextBox.Clear();
            SetStatus("New 2048-bit RSA key pair generated.", Color.DarkBlue);
        };

        buttons.Controls.Add(sendButton);
        buttons.Controls.Add(regenerateButton);
        root.Controls.Add(buttons, 0, 6);

        statusLabel = new Label
        {
            AutoSize = true,
            Font = new Font(Font.FontFamily, 10, FontStyle.Bold),
            ForeColor = Color.DarkSlateGray,
            Padding = new Padding(0, 8, 0, 0),
            Text = $"Ready. Start Application 2 first. Target: {ProxyHost}:{ProxyPort}"
        };
        root.Controls.Add(statusLabel, 0, 7);

        Controls.Add(root);
    }

    private async void SignAndSendButton_Click(object? sender, EventArgs e)
    {
        string message = messageTextBox.Text;

        if (string.IsNullOrWhiteSpace(message))
        {
            SetStatus("Enter a message before signing.", Color.DarkRed);
            return;
        }

        try
        {
            SignaturePacket packet = signatureService.CreatePacket(message);
            signatureTextBox.Text = packet.SignatureBase64;
            publicKeyTextBox.Text = packet.PublicKeyBase64;

            await TcpJsonTransport.SendAsync(ProxyHost, ProxyPort, packet);
            SetStatus($"Signed and sent to Application 2 on {ProxyHost}:{ProxyPort}.", Color.DarkGreen);
        }
        catch (Exception ex)
        {
            SetStatus($"Send failed: {ex.Message}", Color.DarkRed);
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
