using System.Windows.Forms;

namespace ZYRemoteSetup;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        if (args.Any(arg => string.Equals(arg, "--silent", StringComparison.OrdinalIgnoreCase)))
        {
            var launch = args.Any(arg => string.Equals(arg, "--launch", StringComparison.OrdinalIgnoreCase));
            SetupForm.InstallPayload(launch);
            return;
        }

        ApplicationConfiguration.Initialize();
        Application.Run(new SetupForm());
    }
}
