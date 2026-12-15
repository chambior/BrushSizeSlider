using PaintDotNet.FileTypes;

namespace BrushSizeSlider;

/// <summary>
/// Entry point. Paint.NET instantiates every FileType factory at startup (on a background
/// thread). No file type is declared, so the plugin shows up nowhere in the UI; it is only
/// used to kick off injecting the slider into the toolbar.
/// </summary>
public sealed class BrushSizeSliderFactory : IFileTypeFactory
{
    public IFileType[] CreateFileTypes(IFileTypeHost host)
    {
        try
        {
            Injector.Start();
        }
        catch (Exception ex)
        {
            Log.Write("Start failed: " + ex);
        }
        return Array.Empty<IFileType>();
    }
}
