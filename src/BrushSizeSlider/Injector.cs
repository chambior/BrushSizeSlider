using System.Windows.Forms;

namespace BrushSizeSlider;

/// <summary>
/// Waits for Paint.NET's main window to exist, then inserts the slider next to the brush
/// size combobox. Relies only on the public WinForms API and on the "brushSizeComboBox"
/// item name: if an update changes that, the slider simply doesn't appear (no crash).
/// </summary>
internal static class Injector
{
    private const string ComboName = "brushSizeComboBox";
    private const string IncButtonName = "brushSizeIncButton";
    private const int PollMs = 250;
    private const int TimeoutMs = 120_000;

    private static int started;
    private static int attemptQueued;
    private static volatile bool done;
    private static System.Threading.Timer? timer;
    private static DateTime startTime;

    public static void Start()
    {
        if (Interlocked.Exchange(ref started, 1) != 0)
        {
            return;
        }
        Log.Write($"Start (PDN process {Environment.ProcessId}, .NET {Environment.Version})");
        startTime = DateTime.UtcNow;
        timer = new System.Threading.Timer(_ => Poll(), null, PollMs, PollMs);
    }

    private static void Poll()
    {
        if (done)
        {
            return;
        }
        if ((DateTime.UtcNow - startTime).TotalMilliseconds > TimeoutMs)
        {
            Log.Write("Timeout: brush size combobox not found, giving up.");
            Stop();
            return;
        }
        // Only one attempt queued on the UI thread at a time.
        if (Interlocked.CompareExchange(ref attemptQueued, 1, 0) != 0)
        {
            return;
        }
        try
        {
            Form? target = null;
            foreach (Form f in Application.OpenForms.Cast<Form>().ToArray())
            {
                if (f.IsHandleCreated && !f.IsDisposed)
                {
                    target = f;
                    break;
                }
            }
            if (target == null)
            {
                attemptQueued = 0;
                return;
            }
            target.BeginInvoke(new Action(() =>
            {
                try
                {
                    TryInjectOnUIThread();
                }
                catch (Exception ex)
                {
                    Log.Write("Inject failed: " + ex);
                    Stop();
                }
                finally
                {
                    attemptQueued = 0;
                }
            }));
        }
        catch (Exception)
        {
            // Collection modified, window being destroyed, etc.: try again later.
            attemptQueued = 0;
        }
    }

    private static void TryInjectOnUIThread()
    {
        if (done)
        {
            return;
        }
        foreach (Form form in Application.OpenForms.Cast<Form>().ToArray())
        {
            foreach (ToolStrip strip in EnumerateToolStrips(form))
            {
                ToolStripItem? combo = strip.Items.Find(ComboName, searchAllChildren: false).FirstOrDefault();
                if (combo == null)
                {
                    continue;
                }
                done = true;
                Stop();
                Install(strip, combo);
                return;
            }
        }
    }

    private static IEnumerable<ToolStrip> EnumerateToolStrips(Control root)
    {
        var stack = new Stack<Control>();
        stack.Push(root);
        while (stack.Count > 0)
        {
            Control c = stack.Pop();
            if (c is ToolStrip ts)
            {
                yield return ts;
            }
            foreach (Control child in c.Controls)
            {
                stack.Push(child);
            }
        }
    }

    private static void Install(ToolStrip strip, ToolStripItem combo)
    {
        ToolStripItem anchor = strip.Items.Find(IncButtonName, searchAllChildren: false).FirstOrDefault() ?? combo;
        int index = strip.Items.IndexOf(anchor) + 1;

        var slider = new SizeSliderControl();
        var host = new SizeSliderHost(slider, combo);
        strip.Items.Insert(index, host);

        Log.Write($"Installed in '{strip.GetType().FullName}' at index {index} (after '{anchor.Name}').");
    }

    private static void Stop()
    {
        timer?.Dispose();
        timer = null;
    }
}
