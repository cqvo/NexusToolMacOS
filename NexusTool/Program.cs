
using HidApi;
using Mono.Options;
using System.Runtime.InteropServices;

namespace NexusTool;

public class Program
{
    public static bool Quiet { get; private set; } = false;
    private static bool _showHelp;
    private static int? _brightness = null;
    private static bool _info;
    private static bool _loop;
    private static int? _animation = null;
    private static bool _stopanim;
    private static bool _blankscreen;
    private static int? _touch = null;
    private static string? _image = null;

    private static List<string> Extra = [];

    public static int Main(string[] argv)
    {
        ParseCommandlineOptions(argv);

        if (_showHelp) return 1;

        try
        {
            Hid.Init();
            try
            {
                if (OperatingSystem.IsMacOS())
                    SetOpenExclusive(0);

                foreach (DeviceInfo deviceInfo in Hid.Enumerate(0x1b1c, 0x1b8e))
                {
                    if (deviceInfo.UsagePage != 12) continue;

                    using Device device = deviceInfo.ConnectToDevice();
                    Dispatch(device);
                }
            }
            finally
            {
                Hid.Exit();
            }
        }
        catch (DllNotFoundException ex) when (OperatingSystem.IsMacOS() &&
            ex.Message.Contains("libhidapi.dylib", StringComparison.Ordinal))
        {
            Console.Error.WriteLine("Could not load HIDAPI. Run 'brew install hidapi' and rebuild with a matching .NET SDK architecture.");
            return 100;
        }
        catch (Exception ex)
        {
            Console.WriteLine(ex.Message);
            return 100;
        }
        return 0;
    }

    // HIDAPI defaults to seizing the device on macOS. Open it in shared mode.
    [DllImport("libhidapi.dylib", EntryPoint = "hid_darwin_set_open_exclusive", ExactSpelling = true)]
    private static extern void SetOpenExclusive(int openExclusive);

    private static void Dispatch(Device device)
    {
        Nexus nexus = new(device);

        if (_info) nexus.Info();

        if (_brightness != null) nexus.SetBrightness(_brightness.Value);

        if (_animation != null) nexus.PlayAnimation(_animation.Value, _loop);

        if (_stopanim) nexus.StopAnimation();

        if (_blankscreen) nexus.BlankScreen();

        if (_touch != null) nexus.WaitForTouch(_touch.Value);

        if (_image != null) nexus.ShowImage(_image);
    }

    private static void ParseCommandlineOptions(string[] args)
    {
        OptionSet options = new()
        {
            { "q|quiet", "No output, except payload data", q => Quiet = q != null },
            { "I|info", "Show device information", i => _info = i != null },
            { "b|brightness=", "Set brightness (0-100)", (int b) => _brightness = b},
            { "l|loop", "Play animation as a loop", l => _loop = l != null },
            { "p|playanim=", "Play embedded animation (1-3)", (int a) => _animation = a },
            { "s|stopanim", "Stop embedded animation", s => _stopanim = s != null },
            { "c|clearscreen", "Clears the screen", c => _blankscreen = c != null },
            { "t|touch=", "Wait for seconds for a touch/swipe, then report", (int t) => _touch = t },
            { "i|image=", "Load and show an image (640x48 recommended)", (string i) => _image = i },
            { "h|help", "This text :)", h => _showHelp = h != null }
        };

        try
        {
            Extra = options.Parse(args);

        }
        catch (OptionException)
        {
            _showHelp = true;
        }

        if (_showHelp) options.WriteOptionDescriptions(Console.Out);
    }
}
