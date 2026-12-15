using System.Windows.Forms;

namespace BrushSizeSlider;

/// <summary>
/// Attend que la fenêtre principale de Paint.NET existe, puis insère le slider à côté de la
/// combobox de taille de pinceau. Ne dépend que de l'API WinForms publique et du nom de
/// l'élément "brushSizeComboBox" : si une mise à jour change ça, le slider n'apparaît
/// simplement pas (aucun plantage).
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
        // Une seule tentative en file à la fois sur le thread UI.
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
            // Collection modifiée, fenêtre en cours de destruction, etc. : on réessaie plus tard.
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
