using PaintDotNet.FileTypes;

namespace BrushSizeSlider;

/// <summary>
/// Point d'entrée. Paint.NET instancie toutes les fabriques de FileType au démarrage
/// (thread d'arrière-plan). On ne déclare aucun format : le plugin n'apparaît nulle part,
/// on s'en sert uniquement pour lancer l'injection du slider dans la barre d'outils.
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
