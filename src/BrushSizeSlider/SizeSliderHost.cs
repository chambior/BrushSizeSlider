using System.Drawing;
using System.Globalization;
using System.Windows.Forms;

namespace BrushSizeSlider;

/// <summary>
/// Héberge le slider dans la barre d'outils et le synchronise avec la combobox de Paint.NET.
/// La combobox reste la seule source de vérité : écrire dans son texte déclenche la
/// validation de Paint.NET, qui met à jour le réglage de taille (et inversement, tout
/// changement du réglage — molette, raccourcis [ ], boutons ± — réécrit le texte).
/// </summary>
internal sealed class SizeSliderHost : ToolStripControlHost
{
    private const int WidthDips = 130;

    private readonly SizeSliderControl slider;
    private ToolStripItem? combo;
    private bool syncing;

    public SizeSliderHost(SizeSliderControl slider, ToolStripItem combo)
        : base(slider)
    {
        this.slider = slider;
        this.combo = combo;
        Name = "brushSizeSliderHost";
        AutoSize = false;
        Margin = new Padding(2, 1, 2, 1);
        int height = Math.Max(combo.Height - 4, slider.LogicalToDeviceUnits(16));
        Size = new Size(slider.LogicalToDeviceUnits(WidthDips), height);

        combo.TextChanged += OnComboTextChanged;
        combo.AvailableChanged += OnComboAvailableChanged;
        slider.UserValueChanged += OnSliderUserValueChanged;

        Available = combo.Available;
        SyncFromCombo();
    }

    private void OnComboAvailableChanged(object? sender, EventArgs e)
    {
        if (combo != null)
        {
            Available = combo.Available;
        }
    }

    private void OnComboTextChanged(object? sender, EventArgs e)
    {
        if (!syncing)
        {
            SyncFromCombo();
        }
    }

    private void SyncFromCombo()
    {
        if (combo != null && float.TryParse(combo.Text, NumberStyles.Number, CultureInfo.CurrentCulture, out float v))
        {
            slider.Value = v;
        }
    }

    private void OnSliderUserValueChanged(object? sender, EventArgs e)
    {
        if (combo == null)
        {
            return;
        }
        syncing = true;
        try
        {
            combo.Text = slider.Value.ToString("0", CultureInfo.CurrentCulture);
        }
        catch (Exception ex)
        {
            Log.Write("Write to combobox failed: " + ex);
        }
        finally
        {
            syncing = false;
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing && combo != null)
        {
            combo.TextChanged -= OnComboTextChanged;
            combo.AvailableChanged -= OnComboAvailableChanged;
            slider.UserValueChanged -= OnSliderUserValueChanged;
            combo = null;
        }
        base.Dispose(disposing);
    }
}
