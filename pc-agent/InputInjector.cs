using System.Runtime.InteropServices;
using System.Text.Json;

namespace PcAgent;

public sealed class InputInjector(ScreenCaptureService capture)
{
    private const uint MouseEventLeftDown = 0x0002;
    private const uint MouseEventLeftUp = 0x0004;
    private const uint MouseEventRightDown = 0x0008;
    private const uint MouseEventRightUp = 0x0010;
    private const uint MouseEventWheel = 0x0800;
    private const uint InputKeyboard = 1;
    private const uint KeyEventKeyUp = 0x0002;
    private const uint KeyEventUnicode = 0x0004;

    public void Handle(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return;
        }

        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;

        if (!root.TryGetProperty("type", out var typeElement))
        {
            return;
        }

        switch (typeElement.GetString())
        {
            case "pointer":
                HandlePointer(root);
                break;
            case "wheel":
                HandleWheel(root);
                break;
            case "text":
                HandleText(root);
                break;
            case "key":
                HandleKey(root);
                break;
        }
    }

    private void HandlePointer(JsonElement root)
    {
        var action = GetString(root, "action");
        var button = GetString(root, "button") ?? "left";
        var x = GetDouble(root, "x");
        var y = GetDouble(root, "y");
        var point = capture.MapNormalizedPoint(x, y);

        SetCursorPos(point.X, point.Y);

        switch (action)
        {
            case "down":
                mouse_event(GetMouseDownFlag(button), 0, 0, 0, UIntPtr.Zero);
                break;
            case "up":
                mouse_event(GetMouseUpFlag(button), 0, 0, 0, UIntPtr.Zero);
                break;
            case "click":
                mouse_event(GetMouseDownFlag(button), 0, 0, 0, UIntPtr.Zero);
                mouse_event(GetMouseUpFlag(button), 0, 0, 0, UIntPtr.Zero);
                break;
        }
    }

    private static void HandleWheel(JsonElement root)
    {
        var deltaY = (int)Math.Round(GetDouble(root, "deltaY"));
        mouse_event(MouseEventWheel, 0, 0, deltaY, UIntPtr.Zero);
    }

    private static void HandleText(JsonElement root)
    {
        var value = GetString(root, "value");
        if (string.IsNullOrEmpty(value))
        {
            return;
        }

        foreach (var character in value)
        {
            SendUnicode(character);
        }
    }

    private static void HandleKey(JsonElement root)
    {
        var key = GetString(root, "key");
        if (key is null)
        {
            return;
        }

        var virtualKey = key.ToUpperInvariant() switch
        {
            "ENTER" => (byte)0x0D,
            "BACKSPACE" => (byte)0x08,
            "ESC" or "ESCAPE" => (byte)0x1B,
            "TAB" => (byte)0x09,
            "DELETE" => (byte)0x2E,
            "SPACE" => (byte)0x20,
            _ => (byte)0
        };

        if (virtualKey == 0)
        {
            return;
        }

        keybd_event(virtualKey, 0, 0, UIntPtr.Zero);
        keybd_event(virtualKey, 0, KeyEventKeyUp, UIntPtr.Zero);
    }

    private static uint GetMouseDownFlag(string button)
    {
        return string.Equals(button, "right", StringComparison.OrdinalIgnoreCase)
            ? MouseEventRightDown
            : MouseEventLeftDown;
    }

    private static uint GetMouseUpFlag(string button)
    {
        return string.Equals(button, "right", StringComparison.OrdinalIgnoreCase)
            ? MouseEventRightUp
            : MouseEventLeftUp;
    }

    private static string? GetString(JsonElement root, string property)
    {
        return root.TryGetProperty(property, out var value) ? value.GetString() : null;
    }

    private static double GetDouble(JsonElement root, string property)
    {
        return root.TryGetProperty(property, out var value) && value.TryGetDouble(out var result)
            ? result
            : 0;
    }

    private static void SendUnicode(char character)
    {
        var inputs = new[]
        {
            new INPUT
            {
                type = InputKeyboard,
                U = new InputUnion
                {
                    ki = new KEYBDINPUT
                    {
                        wScan = character,
                        dwFlags = KeyEventUnicode
                    }
                }
            },
            new INPUT
            {
                type = InputKeyboard,
                U = new InputUnion
                {
                    ki = new KEYBDINPUT
                    {
                        wScan = character,
                        dwFlags = KeyEventUnicode | KeyEventKeyUp
                    }
                }
            }
        };

        SendInput((uint)inputs.Length, inputs, Marshal.SizeOf<INPUT>());
    }

    [DllImport("user32.dll")]
    private static extern bool SetCursorPos(int x, int y);

    [DllImport("user32.dll")]
    private static extern void mouse_event(uint dwFlags, uint dx, uint dy, int dwData, UIntPtr dwExtraInfo);

    [DllImport("user32.dll")]
    private static extern void keybd_event(byte bVk, byte bScan, uint dwFlags, UIntPtr dwExtraInfo);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern uint SendInput(uint nInputs, INPUT[] pInputs, int cbSize);

    [StructLayout(LayoutKind.Sequential)]
    private struct INPUT
    {
        public uint type;
        public InputUnion U;
    }

    [StructLayout(LayoutKind.Explicit)]
    private struct InputUnion
    {
        [FieldOffset(0)]
        public KEYBDINPUT ki;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct KEYBDINPUT
    {
        public ushort wVk;
        public ushort wScan;
        public uint dwFlags;
        public uint time;
        public UIntPtr dwExtraInfo;
    }
}
