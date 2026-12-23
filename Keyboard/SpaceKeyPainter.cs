using Android.Graphics;

namespace ZBoard.Keyboard;

/// <summary>
/// Zeichnet die Leertaste im World-of-Bytes-Farbverlauf (dieselben Farben wie im App-Symbol,
/// <c>ic_launcher_foreground.xml</c>) – in allen Designs gleich, auch ohne Tastenrahmen.
/// </summary>
sealed class SpaceKeyPainter(float dp)
{
    const float LabelSize = 16;
    const float LabelPadding = 6;
    const int MaxCachedGradients = 4; // geteiltes Layout: zwei Breiten; mehr nur nach Größenänderungen

    static readonly int[] s_colors =
    [
        Color.ParseColor("#B1C740").ToArgb(),
        Color.ParseColor("#6BA942").ToArgb(),
        Color.ParseColor("#3FA9D9").ToArgb(),
        Color.ParseColor("#387ABE").ToArgb(),
    ];

    static readonly float[] s_offsets = [0f, 0.35f, 0.7f, 1f];
    static readonly Color s_pressedOverlay = Color.Argb(80, 0, 0, 0);

    readonly Paint _fill = new(PaintFlags.AntiAlias);
    readonly Paint _label = CreateLabelPaint();

    /// <summary>Verläufe von 0 bis zur Tastenbreite; gezeichnet wird mit verschobener Leinwand.</summary>
    readonly Dictionary<float, LinearGradient> _gradients = [];

    /// <summary>Schrift auf dem Verlauf.</summary>
    public static Color LabelColor { get; } = Color.ParseColor("#07090D");

    public void DrawKey(Canvas canvas, RectF bounds, float radius, bool pressed)
    {
        float width = bounds.Width(), height = bounds.Height();
        if (width <= 0 || height <= 0) return;

        canvas.Save();
        canvas.Translate(bounds.Left, bounds.Top);
        _fill.Color = Color.Black; // deckend: die Deckkraft des Paints gilt auch für den Verlauf
        _fill.SetShader(GradientFor(width));
        canvas.DrawRoundRect(0, 0, width, height, radius, radius, _fill);
        _fill.SetShader(null);
        if (pressed)
        {
            _fill.Color = s_pressedOverlay;
            canvas.DrawRoundRect(0, 0, width, height, radius, radius, _fill);
        }

        canvas.Restore();
    }

    /// <summary>Beschriftung mittig; passt sie nicht in die Taste (geteiltes Layout, Ziffernfeld), wird sie kleiner.</summary>
    public void DrawLabel(Canvas canvas, RectF bounds, string label, Color color, int alpha = 255)
    {
        if (label.Length == 0) return;
        _label.TextSize = LabelSize * dp;
        float available = bounds.Width() - 2 * LabelPadding * dp;
        float needed = _label.MeasureText(label);
        if (available <= 0) return;
        if (needed > available) _label.TextSize *= available / needed;

        _label.Color = color;
        if (alpha < 255) _label.Alpha = alpha;
        float baseline = bounds.CenterY() - (_label.Descent() + _label.Ascent()) / 2;
        canvas.DrawText(label, bounds.CenterX(), baseline, _label);
    }

    LinearGradient GradientFor(float width)
    {
        if (_gradients.TryGetValue(width, out var cached)) return cached;
        if (_gradients.Count >= MaxCachedGradients)
        {
            foreach (var old in _gradients.Values) old.Dispose();
            _gradients.Clear();
        }

        return _gradients[width] = new LinearGradient(0, 0, width, 0, s_colors, s_offsets, Shader.TileMode.Clamp!);
    }

    static Paint CreateLabelPaint()
    {
        // Frei wählbare Schriftstärke erst ab Android 9, davor die nächstliegende Systemschrift
        var typeface = OperatingSystem.IsAndroidVersionAtLeast(28)
            ? Typeface.Create(Typeface.Default, 600, false)
            : Typeface.Create("sans-serif-medium", TypefaceStyle.Normal);
        var paint = new Paint(PaintFlags.AntiAlias) { TextAlign = Paint.Align.Center };
        paint.SetTypeface(typeface);
        return paint;
    }
}
