namespace BrushSizeSlider;

/// <summary>Journal minimal dans %TEMP%\BrushSizeSlider.log (écrasé à chaque lancement).</summary>
internal static class Log
{
    private static readonly object sync = new();
    private static readonly string path = Path.Combine(Path.GetTempPath(), "BrushSizeSlider.log");
    private static bool started;

    public static void Write(string message)
    {
        try
        {
            lock (sync)
            {
                string line = $"{DateTime.Now:HH:mm:ss.fff} {message}{Environment.NewLine}";
                if (!started)
                {
                    started = true;
                    File.WriteAllText(path, line);
                }
                else
                {
                    File.AppendAllText(path, line);
                }
            }
        }
        catch
        {
            // Le journal ne doit jamais faire planter Paint.NET.
        }
    }
}
