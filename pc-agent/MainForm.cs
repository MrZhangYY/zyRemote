using System.Diagnostics;
using System.Drawing;
using System.Net;
using System.Text;
using System.Windows.Forms;

namespace PcAgent;

public sealed class MainForm : Form
{
    private readonly int _port;
    private readonly string _pin;
    private readonly IReadOnlyList<IPAddress> _addresses;

    public MainForm(int port, string pin, IReadOnlyList<IPAddress> addresses)
    {
        _port = port;
        _pin = pin;
        _addresses = addresses;

        Text = "ZY Remote";
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(920, 660);
        Size = new Size(920, 660);
        BackColor = Color.FromArgb(248, 249, 250);
        Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Regular, GraphicsUnit.Point);

        var iconPath = Path.Combine(AppContext.BaseDirectory, "zy-icon.ico");
        if (File.Exists(iconPath))
        {
            Icon = new Icon(iconPath);
        }

        BuildLayout();
    }

    private void BuildLayout()
    {
        var header = new Panel
        {
            Dock = DockStyle.Top,
            Height = 112,
            BackColor = Color.FromArgb(1, 22, 74)
        };
        Controls.Add(header);

        var logo = CreateLogo();
        header.Controls.Add(logo);

        var title = new Label
        {
            Text = "ZY Remote",
            ForeColor = Color.White,
            Font = new Font(Font.FontFamily, 24F, FontStyle.Bold),
            AutoSize = true,
            Location = new Point(300, 24)
        };
        header.Controls.Add(title);

        var subtitle = new Label
        {
            Text = "Android PC Remote Agent",
            ForeColor = Color.FromArgb(220, 230, 255),
            Font = new Font(Font.FontFamily, 10.5F, FontStyle.Regular),
            AutoSize = true,
            Location = new Point(304, 68)
        };
        header.Controls.Add(subtitle);

        var body = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(28),
            ColumnCount = 2,
            RowCount = 2,
            BackColor = Color.FromArgb(248, 249, 250)
        };
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42));
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58));
        body.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        body.RowStyles.Add(new RowStyle(SizeType.Absolute, 76));
        Controls.Add(body);

        body.Controls.Add(CreatePinPanel(), 0, 0);
        body.Controls.Add(CreateAddressPanel(), 1, 0);

        var footer = CreateFooter();
        body.SetColumnSpan(footer, 2);
        body.Controls.Add(footer, 0, 1);
    }

    private PictureBox CreateLogo()
    {
        var picture = new PictureBox
        {
            BackColor = Color.White,
            SizeMode = PictureBoxSizeMode.Zoom,
            Size = new Size(238, 72),
            Location = new Point(28, 20),
            Padding = new Padding(12)
        };

        var logoPath = Path.Combine(AppContext.BaseDirectory, "zy-logo.png");
        if (File.Exists(logoPath))
        {
            picture.Image = Image.FromFile(logoPath);
        }

        return picture;
    }

    private Control CreatePinPanel()
    {
        var panel = CreateCard();

        var label = new Label
        {
            Text = "Connection PIN",
            ForeColor = Color.FromArgb(85, 95, 112),
            Font = new Font(Font.FontFamily, 13F, FontStyle.Regular),
            AutoSize = true,
            Location = new Point(28, 30)
        };
        panel.Controls.Add(label);

        var pin = new Label
        {
            Text = _pin,
            ForeColor = Color.FromArgb(5, 96, 246),
            Font = new Font("Consolas", 38F, FontStyle.Bold),
            AutoSize = true,
            Location = new Point(26, 76)
        };
        panel.Controls.Add(pin);

        var port = new Label
        {
            Text = $"Port: {_port}",
            ForeColor = Color.FromArgb(51, 65, 85),
            Font = new Font(Font.FontFamily, 12F, FontStyle.Regular),
            AutoSize = true,
            Location = new Point(30, 166)
        };
        panel.Controls.Add(port);

        var discovery = new Label
        {
            Text = $"Discovery UDP: {DiscoveryService.DiscoveryPort}",
            ForeColor = Color.FromArgb(51, 65, 85),
            Font = new Font(Font.FontFamily, 10.5F, FontStyle.Regular),
            AutoSize = true,
            Location = new Point(30, 198)
        };
        panel.Controls.Add(discovery);

        var status = new Label
        {
            Text = "● Service running",
            ForeColor = Color.FromArgb(22, 163, 74),
            Font = new Font(Font.FontFamily, 12F, FontStyle.Bold),
            AutoSize = true,
            Location = new Point(30, 232)
        };
        panel.Controls.Add(status);

        var hint = new Label
        {
            Text = "Open the Android app, tap Scan, then enter this PIN. Allow private network access if Windows Firewall asks.",
            ForeColor = Color.FromArgb(100, 116, 139),
            Font = new Font(Font.FontFamily, 10F, FontStyle.Regular),
            Size = new Size(284, 86),
            Location = new Point(30, 284)
        };
        panel.Controls.Add(hint);

        return panel;
    }

    private Control CreateAddressPanel()
    {
        var panel = CreateCard();

        var title = new Label
        {
            Text = "LAN addresses",
            ForeColor = Color.FromArgb(30, 60, 114),
            Font = new Font(Font.FontFamily, 15F, FontStyle.Bold),
            AutoSize = true,
            Location = new Point(26, 30)
        };
        panel.Controls.Add(title);

        var addressText = new TextBox
        {
            Text = BuildConnectionText(),
            ReadOnly = true,
            Multiline = true,
            BorderStyle = BorderStyle.FixedSingle,
            BackColor = Color.White,
            ForeColor = Color.FromArgb(15, 23, 42),
            Font = new Font("Consolas", 11F, FontStyle.Regular),
            Location = new Point(28, 76),
            Size = new Size(456, 226),
            ScrollBars = ScrollBars.Vertical
        };
        panel.Controls.Add(addressText);

        var copyButton = CreatePrimaryButton("Copy details");
        copyButton.Location = new Point(28, 324);
        copyButton.Click += (_, _) =>
        {
            Clipboard.SetText(BuildConnectionText());
            MessageBox.Show("Connection details copied.", "ZY Remote", MessageBoxButtons.OK, MessageBoxIcon.Information);
        };
        panel.Controls.Add(copyButton);

        return panel;
    }

    private Control CreateFooter()
    {
        var panel = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.Transparent
        };

        var helpButton = CreateSecondaryButton("Help");
        helpButton.Location = new Point(0, 18);
        helpButton.Click += (_, _) => MessageBox.Show(
            "Open the Android app, scan this computer, then enter the PIN shown here.",
            "ZY Remote",
            MessageBoxButtons.OK,
            MessageBoxIcon.Information);
        panel.Controls.Add(helpButton);

        var exitButton = CreateSecondaryButton("Exit");
        exitButton.Location = new Point(160, 18);
        exitButton.Click += (_, _) => Close();
        panel.Controls.Add(exitButton);

        return panel;
    }

    private Panel CreateCard()
    {
        return new Panel
        {
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 0, 18, 0),
            BackColor = Color.White
        };
    }

    private Button CreatePrimaryButton(string text)
    {
        var button = new Button
        {
            Text = text,
            Size = new Size(146, 42),
            BackColor = Color.FromArgb(5, 96, 246),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = new Font(Font.FontFamily, 10F, FontStyle.Bold)
        };
        button.FlatAppearance.BorderSize = 0;
        return button;
    }

    private Button CreateSecondaryButton(string text)
    {
        var button = new Button
        {
            Text = text,
            Size = new Size(140, 40),
            BackColor = Color.White,
            ForeColor = Color.FromArgb(5, 96, 246),
            FlatStyle = FlatStyle.Flat,
            Font = new Font(Font.FontFamily, 10F, FontStyle.Bold)
        };
        button.FlatAppearance.BorderColor = Color.FromArgb(5, 96, 246);
        button.FlatAppearance.BorderSize = 1;
        return button;
    }

    private string BuildConnectionText()
    {
        var builder = new StringBuilder();
        builder.AppendLine($"PIN: {_pin}");
        builder.AppendLine($"Port: {_port}");
        builder.AppendLine($"Discovery UDP: {DiscoveryService.DiscoveryPort}");
        builder.AppendLine();

        if (_addresses.Count == 0)
        {
            builder.AppendLine("No LAN address detected.");
            return builder.ToString();
        }

        foreach (var address in _addresses)
        {
            builder.AppendLine($"http://{address}:{_port}");
        }

        return builder.ToString();
    }
}
