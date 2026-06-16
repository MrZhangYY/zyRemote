using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using System.Windows.Forms;
using PcAgent;

internal static class Program
{
    private const int DefaultPort = 5055;
    private const string Version = "0.7.0";

    [STAThread]
    public static async Task Main(string[] args)
    {
        var port = GetPort(args) ?? DefaultPort;
        var app = BuildApp(args, port);
        var auth = app.Services.GetRequiredService<AuthService>();
        var addresses = GetLanAddresses().ToArray();

        ApplicationConfiguration.Initialize();

        try
        {
            await app.StartAsync();
        }
        catch (Exception error)
        {
            MessageBox.Show(
                $"Windows Agent failed to start.\n\n{error.Message}",
                "ZY Remote",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
            return;
        }

        try
        {
            Application.Run(new MainForm(port, auth.Pin, addresses));
        }
        finally
        {
            await app.StopAsync();
            await app.DisposeAsync();
        }
    }

    private static WebApplication BuildApp(string[] args, int port)
    {
        var builder = WebApplication.CreateBuilder(args);
        builder.WebHost.UseUrls($"http://0.0.0.0:{port}");
        builder.Logging.ClearProviders();

        builder.Services.AddSingleton<AuthService>();
        builder.Services.AddSingleton<ScreenCaptureService>();
        builder.Services.AddSingleton<InputInjector>();
        builder.Services.AddSingleton(new AgentSettings(port, Version));
        builder.Services.AddHostedService<DiscoveryService>();

        var app = builder.Build();
        app.UseWebSockets();

        app.MapGet("/", (AuthService auth) => Results.Text(
            "PC Agent is running.\n" +
            $"PIN: {auth.Pin}\n" +
            "Open the Android app and connect to this computer.\n",
            "text/plain"));

        app.MapGet("/api/info", (AuthService auth, ScreenCaptureService capture) =>
        {
            var screen = capture.GetScreenInfo();
            return Results.Json(new
            {
                name = Environment.MachineName,
                pinRequired = true,
                screen,
                version = Version
            });
        });

        app.MapGet("/api/auth", (string pin, AuthService auth, ScreenCaptureService capture) =>
        {
            if (!auth.ValidatePin(pin))
            {
                return Results.Unauthorized();
            }

            var token = auth.CreateSession();
            return Results.Json(new
            {
                success = true,
                token,
                screen = capture.GetScreenInfo()
            });
        });

        app.MapGet("/snapshot", async (
            HttpContext context,
            string token,
            int? maxWidth,
            int? quality,
            AuthService auth,
            ScreenCaptureService capture) =>
        {
            if (!auth.ValidateToken(token))
            {
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                return;
            }

            var jpeg = capture.CaptureJpeg(NormalizeMaxWidth(maxWidth), NormalizeQuality(quality));
            context.Response.ContentType = "image/jpeg";
            context.Response.Headers.CacheControl = "no-store";
            await context.Response.Body.WriteAsync(jpeg, context.RequestAborted);
        });

        app.MapGet("/stream", async (
            HttpContext context,
            string token,
            int? maxWidth,
            int? quality,
            AuthService auth,
            ScreenCaptureService capture) =>
        {
            if (!auth.ValidateToken(token))
            {
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                return;
            }

            context.Response.ContentType = "multipart/x-mixed-replace; boundary=frame";
            context.Response.Headers.CacheControl = "no-store";
            var normalizedMaxWidth = NormalizeMaxWidth(maxWidth);
            var normalizedQuality = NormalizeQuality(quality);

            while (!context.RequestAborted.IsCancellationRequested)
            {
                var jpeg = capture.CaptureJpeg(normalizedMaxWidth, normalizedQuality);
                var header = Encoding.ASCII.GetBytes(
                    $"--frame\r\nContent-Type: image/jpeg\r\nContent-Length: {jpeg.Length}\r\n\r\n");
                await context.Response.Body.WriteAsync(header, context.RequestAborted);
                await context.Response.Body.WriteAsync(jpeg, context.RequestAborted);
                await context.Response.Body.WriteAsync(Encoding.ASCII.GetBytes("\r\n"), context.RequestAborted);
                await context.Response.Body.FlushAsync(context.RequestAborted);
                await Task.Delay(90, context.RequestAborted);
            }
        });

        app.MapPost("/api/control", async (HttpContext context, string token, AuthService auth, InputInjector input) =>
        {
            if (!auth.ValidateToken(token))
            {
                return Results.Unauthorized();
            }

            using var reader = new StreamReader(context.Request.Body, Encoding.UTF8);
            var json = await reader.ReadToEndAsync(context.RequestAborted);
            input.Handle(json);
            return Results.Ok(new { ok = true });
        });

        app.Map("/control", async (HttpContext context, AuthService auth, InputInjector input) =>
        {
            if (!context.WebSockets.IsWebSocketRequest)
            {
                context.Response.StatusCode = StatusCodes.Status400BadRequest;
                return;
            }

            var token = context.Request.Query["token"].ToString();
            if (!auth.ValidateToken(token))
            {
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                return;
            }

            using var socket = await context.WebSockets.AcceptWebSocketAsync();
            var buffer = new byte[8192];

            while (!context.RequestAborted.IsCancellationRequested &&
                   socket.State == System.Net.WebSockets.WebSocketState.Open)
            {
                var result = await socket.ReceiveAsync(buffer, context.RequestAborted);
                if (result.MessageType == System.Net.WebSockets.WebSocketMessageType.Close)
                {
                    await socket.CloseAsync(
                        System.Net.WebSockets.WebSocketCloseStatus.NormalClosure,
                        "closing",
                        context.RequestAborted);
                    break;
                }

                var json = Encoding.UTF8.GetString(buffer, 0, result.Count);
                input.Handle(json);
            }
        });

        return app;
    }

    private static int? GetPort(string[] args)
    {
        for (var i = 0; i < args.Length - 1; i++)
        {
            if (args[i] == "--port" && int.TryParse(args[i + 1], out var port))
            {
                return port;
            }
        }

        return null;
    }

    private static int NormalizeMaxWidth(int? maxWidth)
    {
        return Math.Clamp(maxWidth ?? 1280, 800, 2560);
    }

    private static long NormalizeQuality(int? quality)
    {
        return Math.Clamp(quality ?? 68, 45, 92);
    }

    private static IEnumerable<IPAddress> GetLanAddresses()
    {
        foreach (var networkInterface in NetworkInterface.GetAllNetworkInterfaces())
        {
            if (networkInterface.OperationalStatus != OperationalStatus.Up)
            {
                continue;
            }

            var properties = networkInterface.GetIPProperties();
            foreach (var address in properties.UnicastAddresses)
            {
                if (address.Address.AddressFamily == AddressFamily.InterNetwork &&
                    !IPAddress.IsLoopback(address.Address))
                {
                    yield return address.Address;
                }
            }
        }
    }
}
