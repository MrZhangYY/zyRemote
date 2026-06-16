using System.Diagnostics;
using System.Drawing;
using System.Reflection;
using System.Windows.Forms;

namespace ZYRemoteSetup;

public sealed class SetupForm : Form
{
    private readonly Label _status;
    private readonly Button _installButton;
    private readonly CheckBox _launchAfterInstall;

    public SetupForm()
    {
        Text = "ZY Remote Setup";
        StartPosition = FormStartPosition.CenterScreen;
        Size = new Size(680, 440);
        MinimumSize = Size;
        MaximumSize = Size;
        BackColor = Color.FromArgb(248, 249, 250);
        Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Regular, GraphicsUnit.Point);

        var iconPath = Path.Combine(AppContext.BaseDirectory, "zy-icon.ico");
        if (File.Exists(iconPath))
        {
            Icon = new Icon(iconPath);
        }

        var header = new Panel
        {
            Dock = DockStyle.Top,
            Height = 128,
            BackColor = Color.FromArgb(1, 22, 74)
        };
        Controls.Add(header);

        var logo = new PictureBox
        {
            Location = new Point(28, 26),
            Size = new Size(230, 76),
            BackColor = Color.White,
            SizeMode = PictureBoxSizeMode.Zoom
        };
        logo.Image = LoadLogo();
        header.Controls.Add(logo);

        var title = new Label
        {
            Text = "ZY Remote Setup",
            ForeColor = Color.White,
            Font = new Font(Font.FontFamily, 23F, FontStyle.Bold),
            AutoSize = true,
            Location = new Point(292, 46)
        };
        header.Controls.Add(title);

        var installDir = GetInstallDirectory();
        var pathLabel = new Label
        {
            Text = "安装位置",
            ForeColor = Color.FromArgb(30, 60, 114),
            Font = new Font(Font.FontFamily, 13F, FontStyle.Bold),
            AutoSize = true,
            Location = new Point(34, 158)
        };
        Controls.Add(pathLabel);

        var pathBox = new TextBox
        {
            Text = installDir,
            ReadOnly = true,
            BorderStyle = BorderStyle.FixedSingle,
            BackColor = Color.White,
            ForeColor = Color.FromArgb(15, 23, 42),
            Location = new Point(38, 192),
            Size = new Size(590, 30)
        };
        Controls.Add(pathBox);

        _launchAfterInstall = new CheckBox
        {
            Text = "安装完成后启动 ZY Remote",
            Checked = true,
            AutoSize = true,
            ForeColor = Color.FromArgb(51, 65, 85),
            Location = new Point(38, 246)
        };
        Controls.Add(_launchAfterInstall);

        _status = new Label
        {
            Text = "准备安装。安装器会创建桌面和开始菜单快捷方式。",
            ForeColor = Color.FromArgb(100, 116, 139),
            AutoSize = false,
            Location = new Point(38, 286),
            Size = new Size(590, 46)
        };
        Controls.Add(_status);

        _installButton = new Button
        {
            Text = "安装",
            Size = new Size(142, 44),
            Location = new Point(38, 348),
            BackColor = Color.FromArgb(5, 96, 246),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = new Font(Font.FontFamily, 11F, FontStyle.Bold)
        };
        _installButton.FlatAppearance.BorderSize = 0;
        _installButton.Click += async (_, _) => await InstallAsync();
        Controls.Add(_installButton);

        var closeButton = new Button
        {
            Text = "关闭",
            Size = new Size(120, 44),
            Location = new Point(194, 348),
            BackColor = Color.White,
            ForeColor = Color.FromArgb(5, 96, 246),
            FlatStyle = FlatStyle.Flat,
            Font = new Font(Font.FontFamily, 11F, FontStyle.Bold)
        };
        closeButton.FlatAppearance.BorderColor = Color.FromArgb(5, 96, 246);
        closeButton.FlatAppearance.BorderSize = 1;
        closeButton.Click += (_, _) => Close();
        Controls.Add(closeButton);
    }

    private async Task InstallAsync()
    {
        _installButton.Enabled = false;
        _status.Text = "正在安装...";

        try
        {
            await Task.Run(() => InstallPayload(_launchAfterInstall.Checked));
            _status.Text = "安装完成。";
            MessageBox.Show("ZY Remote 已安装完成。", "ZY Remote Setup", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception error)
        {
            _status.Text = "安装失败。";
            MessageBox.Show(error.Message, "ZY Remote Setup", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            _installButton.Enabled = true;
        }
    }

    public static void InstallPayload(bool launchAfterInstall)
    {
        StopRunningAgents();

        var installDir = GetInstallDirectory();
        Directory.CreateDirectory(installDir);

        var assembly = Assembly.GetExecutingAssembly();
        foreach (var resourceName in assembly.GetManifestResourceNames().Where(name => name.StartsWith("payload.", StringComparison.Ordinal)))
        {
            var fileName = resourceName["payload.".Length..];
            var targetPath = Path.Combine(installDir, fileName);
            using var input = assembly.GetManifestResourceStream(resourceName)
                              ?? throw new InvalidOperationException($"Missing resource: {resourceName}");
            using var output = File.Create(targetPath);
            input.CopyTo(output);
        }

        CreateShortcuts(installDir);

        if (launchAfterInstall)
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = Path.Combine(installDir, "PcAgent.exe"),
                Arguments = "--port 5055",
                WorkingDirectory = installDir,
                UseShellExecute = true
            });
        }
    }

    private static void StopRunningAgents()
    {
        foreach (var process in Process.GetProcessesByName("PcAgent"))
        {
            try
            {
                process.Kill();
                process.WaitForExit(3000);
            }
            catch
            {
                // Best effort. If the file is still locked, extraction will report the real failure.
            }
        }
    }

    private static void CreateShortcuts(string installDir)
    {
        var desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
        var startMenu = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.StartMenu),
            "Programs",
            "ZY");
        Directory.CreateDirectory(startMenu);

        CreateShortcut(Path.Combine(desktop, "ZY Remote.lnk"), installDir);
        CreateShortcut(Path.Combine(startMenu, "ZY Remote.lnk"), installDir);
    }

    private static void CreateShortcut(string shortcutPath, string installDir)
    {
        var shellType = Type.GetTypeFromProgID("WScript.Shell")
                        ?? throw new InvalidOperationException("WScript.Shell is not available.");
        dynamic shell = Activator.CreateInstance(shellType)
                        ?? throw new InvalidOperationException("Could not create shortcut shell.");
        dynamic shortcut = shell.CreateShortcut(shortcutPath);
        shortcut.TargetPath = Path.Combine(installDir, "PcAgent.exe");
        shortcut.Arguments = "--port 5055";
        shortcut.WorkingDirectory = installDir;
        shortcut.IconLocation = Path.Combine(installDir, "PcAgent.exe");
        shortcut.Save();
    }

    private static string GetInstallDirectory()
    {
        return Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "ZY",
            "ZYRemote");
    }

    private static Image? LoadLogo()
    {
        var assembly = Assembly.GetExecutingAssembly();
        using var stream = assembly.GetManifestResourceStream("branding.logo.png");
        return stream is null ? null : Image.FromStream(stream);
    }
}
