using System.Drawing;
using System.Globalization;
using System.Windows.Forms;

namespace BrushSizeSlider;

/// <summary>
/// Slider horizontal à échelle logarithmique (1 → 2000), valeurs entières.
/// Dessin inspiré du slider de Dureté/Espacement de Paint.NET.
/// </summary>
internal sealed class SizeSliderControl : Control
{
    public const float DefaultMin = 1f;
    public const float DefaultMax = 2000f;

    private float minValue = DefaultMin;
    private float maxValue = DefaultMax;
    private float value = DefaultMin;
    private bool tracking;
    private bool hovering;

    /// <summary>Déclenché uniquement quand l'utilisateur change la valeur via le slider.</summary>
    public event EventHandler? UserValueChanged;

    public SizeSliderControl()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint
               | ControlStyles.OptimizedDoubleBuffer
               | ControlStyles.UserPaint
               | ControlStyles.ResizeRedraw
               | ControlStyles.Selectable, true);
        TabStop = false;
        Name = "brushSizeSlider";
        AccessibleName = "Brush size slider";
        AccessibleRole = AccessibleRole.Slider;
        Cursor = Cursors.Hand;
    }

    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public float Value
    {
        get => value;
        set
        {
            float v = Math.Clamp(value, minValue, maxValue);
            if (v != this.value)
            {
                this.value = v;
                AccessibleDescription = v.ToString(CultureInfo.CurrentCulture);
                Invalidate();
            }
        }
    }

    // ---- Échelle logarithmique ----

    private float ValueToFraction(float v)
    {
        double lo = Math.Log(minValue), hi = Math.Log(maxValue);
        return (float)Math.Clamp((Math.Log(Math.Max(v, minValue)) - lo) / (hi - lo), 0, 1);
    }

    private float FractionToValue(float t)
    {
        double lo = Math.Log(minValue), hi = Math.Log(maxValue);
        double v = Math.Exp(lo + Math.Clamp(t, 0f, 1f) * (hi - lo));
        return (float)Math.Clamp(Math.Round(v, MidpointRounding.AwayFromZero), minValue, maxValue);
    }

    private Rectangle TrackRect
    {
        get
        {
            Rectangle r = ClientRectangle;
            int inset = LogicalToDeviceUnits(2);
            r.Inflate(-inset, -inset);
            return r;
        }
    }

    private void SetFromUser(float newValue)
    {
        newValue = Math.Clamp(newValue, minValue, maxValue);
        if (newValue != value)
        {
            Value = newValue;
            UserValueChanged?.Invoke(this, EventArgs.Empty);
            Update();
        }
    }

    private void SetFromMouseX(int x)
    {
        Rectangle tr = TrackRect;
        if (tr.Width <= 0)
        {
            return;
        }
        SetFromUser(FractionToValue((float)(x - tr.Left) / tr.Width));
    }

    // ---- Souris ----

    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left)
        {
            tracking = true;
            Capture = true;
            SetFromMouseX(e.X);
        }
        base.OnMouseDown(e);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        if (tracking)
        {
            SetFromMouseX(e.X);
        }
        base.OnMouseMove(e);
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        if (tracking && e.Button == MouseButtons.Left)
        {
            tracking = false;
            Capture = false;
            Invalidate();
        }
        base.OnMouseUp(e);
    }

    protected override void OnMouseCaptureChanged(EventArgs e)
    {
        tracking = false;
        base.OnMouseCaptureChanged(e);
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        // Pas proportionnel (~10 %), au minimum 1 ; Ctrl = pas de 1.
        int notches = e.Delta / SystemInformation.MouseWheelScrollDelta;
        if (notches == 0)
        {
            notches = Math.Sign(e.Delta);
        }
        float step = (ModifierKeys & Keys.Control) != 0 ? 1f : Math.Max(1f, MathF.Round(value * 0.1f));
        SetFromUser(value + notches * step);
        if (e is HandledMouseEventArgs h)
        {
            h.Handled = true;
        }
        base.OnMouseWheel(e);
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        hovering = true;
        Invalidate();
        base.OnMouseEnter(e);
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        hovering = false;
        Invalidate();
        base.OnMouseLeave(e);
    }

    // ---- Dessin ----

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        // Mêmes couleurs que les sliders natifs Dureté/Espacement (relevées en thème clair et sombre).
        Color back = Parent?.BackColor ?? SystemColors.Control;
        Color trackBack = Color.FromArgb(0xCF, 0xCF, 0xCF);
        Color border = Color.FromArgb(0xA0, 0xA0, 0xA0);
        Color fill = Enabled ? (hovering || tracking ? Color.FromArgb(0x1A, 0x86, 0xD9) : Color.FromArgb(0x00, 0x78, 0xD4)) : SystemColors.Control;
        Color fillText = Enabled ? Color.White : SystemColors.GrayText;
        Color text = Enabled ? Color.Black : SystemColors.GrayText;

        g.Clear(back);
        Rectangle outer = ClientRectangle;
        outer.Width -= 1;
        outer.Height -= 1;
        using (var b = new SolidBrush(trackBack))
        {
            g.FillRectangle(b, outer);
        }
        using (var p = new Pen(border))
        {
            g.DrawRectangle(p, outer);
        }

        Rectangle tr = TrackRect;
        int fillWidth = (int)Math.Round(tr.Width * ValueToFraction(value));
        var fillRect = new Rectangle(tr.Left, tr.Top, fillWidth, tr.Height);
        using (var b = new SolidBrush(fill))
        {
            g.FillRectangle(b, fillRect);
        }

        string label = value.ToString("0", CultureInfo.CurrentCulture);
        var textRect = Rectangle.Inflate(tr, -LogicalToDeviceUnits(2), 0);
        const TextFormatFlags flags = TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding;
        TextRenderer.DrawText(g, label, Font, textRect, text, flags);
        if (fillWidth > 0)
        {
            g.SetClip(fillRect);
            TextRenderer.DrawText(g, label, Font, textRect, fillText, flags);
            g.ResetClip();
        }
    }

}
