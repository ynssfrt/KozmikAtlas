using System.Drawing.Drawing2D;
using KozmikAtlas.WinForms.Theme;

namespace KozmikAtlas.WinForms.Controls;

/// <summary>
/// Double-buffered animated cosmic nebula & twinkling starfield banner for the Dashboard hero.
/// Pure WinForms GDI+ — lightweight, smooth (~30 FPS), zero external dependencies, DPI-friendly.
/// </summary>
public sealed class CosmicStarfieldBanner : Panel
{
    private readonly System.Windows.Forms.Timer _timer;
    private readonly List<Star> _stars = new();
    private float _phase;
    private int _completedCount;
    private int _totalCount;
    private float _displayPct;
    private float _targetPct;

    public void SetDiscoveryProgress(int completed, int total)
    {
        _completedCount = Math.Max(0, completed);
        _totalCount = Math.Max(0, total);
        _targetPct = _totalCount > 0 ? Math.Clamp(_completedCount * 100f / _totalCount, 0f, 100f) : 0f;
        Invalidate();
    }

    private sealed class Star
    {
        public float X;          // normalized 0..1
        public float Y;          // normalized 0..1
        public float Radius;     // px
        public float Speed;      // drift speed
        public float Twinkle;    // phase offset
        public Color Tint;
    }

    public CosmicStarfieldBanner()
    {
        DoubleBuffered = true;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);

        var rng = new Random(42);
        var tints = new[]
        {
            Color.FromArgb(255, 255, 255),
            Color.FromArgb(196, 220, 255),
            Color.FromArgb(254, 240, 199),
            Color.FromArgb(167, 243, 208),
            Color.FromArgb(221, 214, 254)
        };

        for (var i = 0; i < 68; i++)
        {
            _stars.Add(new Star
            {
                X = (float)rng.NextDouble(),
                Y = (float)rng.NextDouble(),
                Radius = 0.8f + (float)rng.NextDouble() * 1.9f,
                Speed = 0.00018f + (float)rng.NextDouble() * 0.00045f,
                Twinkle = (float)(rng.NextDouble() * Math.PI * 2),
                Tint = tints[rng.Next(tints.Length)]
            });
        }

        _timer = new System.Windows.Forms.Timer { Interval = 36 };
        _timer.Tick += (_, _) =>
        {
            if (!Visible || Width <= 0 || Height <= 0)
                return;

            _phase += 0.055f;
            var pctDiff = _targetPct - _displayPct;
            if (Math.Abs(pctDiff) > 0.2f)
                _displayPct += pctDiff * 0.14f;
            else
                _displayPct = _targetPct;

            foreach (var s in _stars)
            {
                s.X += s.Speed;
                if (s.X > 1.02f)
                    s.X = -0.02f;
            }

            Invalidate();
        };
        _timer.Start();
    }

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var rect = ClientRectangle;
        if (rect.Width <= 0 || rect.Height <= 0)
            return;

        // Deep cosmic gradient
        var leftColor = AtlasTheme.IsDark ? Color.FromArgb(9, 14, 28) : Color.FromArgb(13, 25, 48);
        var midColor = AtlasTheme.IsDark ? Color.FromArgb(19, 28, 54) : Color.FromArgb(22, 42, 76);
        var rightColor = AtlasTheme.IsDark ? Color.FromArgb(28, 22, 58) : Color.FromArgb(30, 52, 92);

        using (var bg = new LinearGradientBrush(rect, leftColor, rightColor, 18f))
        {
            var cb = new ColorBlend(3)
            {
                Colors = new[] { leftColor, midColor, rightColor },
                Positions = new[] { 0f, 0.55f, 1f }
            };
            bg.InterpolationColors = cb;
            g.FillRectangle(bg, rect);
        }

        // Subtle breathing nebula glows
        var glowShift = (float)Math.Sin(_phase * 0.35f) * 14f;
        DrawNebulaGlow(g, rect.Width * 0.78f + glowShift, rect.Height * 0.30f, 185, Color.FromArgb(46, 99, 102, 241));
        DrawNebulaGlow(g, rect.Width * 0.56f - glowShift, rect.Height * 0.85f, 155, Color.FromArgb(38, 20, 184, 166));
        DrawNebulaGlow(g, rect.Width * 0.14f, rect.Height * 0.25f, 130, Color.FromArgb(26, 168, 85, 247));

        // Subtle orbital arcs on right side
        using (var orbitPen = new Pen(Color.FromArgb(28, 186, 230, 253), 1f))
        {
            g.DrawEllipse(orbitPen, rect.Width - 260, -55, 240, 240);
            g.DrawEllipse(orbitPen, rect.Width - 310, -85, 340, 340);
        }

        // Twinkling drifting stars
        foreach (var s in _stars)
        {
            var alpha = (int)(110 + 135 * (0.5 + 0.5 * Math.Sin(_phase + s.Twinkle)));
            var px = s.X * rect.Width;
            var py = s.Y * rect.Height;
            using var brush = new SolidBrush(Color.FromArgb(Math.Clamp(alpha, 30, 255), s.Tint));
            g.FillEllipse(brush, px - s.Radius, py - s.Radius, s.Radius * 2f, s.Radius * 2f);
        }

        // Subtle bottom accent line
        using var bottomPen = new Pen(Color.FromArgb(80, 56, 189, 248), 2f);
        g.DrawLine(bottomPen, 0, rect.Height - 1, rect.Width, rect.Height - 1);

        // Right-side glowing orbital progress ring (visible when banner is wide enough)
        if (_totalCount > 0 && rect.Width >= 900)
        {
            var ringSize = 84f;
            var rx = rect.Width - ringSize - 32f;
            var ry = (rect.Height - ringSize) * 0.5f;
            var ringRect = new RectangleF(rx, ry, ringSize, ringSize);

            using (var trackBg = new SolidBrush(Color.FromArgb(42, 15, 23, 42)))
                g.FillEllipse(trackBg, ringRect);
            using (var trackPen = new Pen(Color.FromArgb(60, 148, 163, 184), 6f))
                g.DrawEllipse(trackPen, ringRect);

            var sweep = Math.Clamp(_displayPct / 100f * 360f, 0f, 360f);
            if (sweep > 1f)
            {
                using var arcBrush = new LinearGradientBrush(ringRect, Color.FromArgb(45, 212, 191), Color.FromArgb(99, 102, 241), 45f);
                using var arcPen = new Pen(arcBrush, 6f) { StartCap = LineCap.Round, EndCap = LineCap.Round };
                g.DrawArc(arcPen, ringRect, -90f, sweep);
            }

            var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            using var pctFont = new Font("Segoe UI", 12.5f, FontStyle.Bold);
            using var subFont = new Font("Segoe UI", 7.25f, FontStyle.Regular);
            using var whiteBrush = new SolidBrush(Color.White);
            using var subBrush = new SolidBrush(Color.FromArgb(186, 230, 253));

            g.DrawString($"%{Math.Round(_displayPct):0}", pctFont, whiteBrush, new RectangleF(rx, ry + 16f, ringSize, 26f), sf);
            g.DrawString($"{_completedCount}/{_totalCount} keşif", subFont, subBrush, new RectangleF(rx, ry + 45f, ringSize, 18f), sf);
        }
    }

    private static void DrawNebulaGlow(Graphics g, float cx, float cy, float radius, Color centerColor)
    {
        using var path = new GraphicsPath();
        path.AddEllipse(cx - radius, cy - radius, radius * 2, radius * 2);
        using var pgb = new PathGradientBrush(path)
        {
            CenterColor = centerColor,
            SurroundColors = new[] { Color.Transparent }
        };
        g.FillPath(pgb, path);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _timer.Stop();
            _timer.Dispose();
        }

        base.Dispose(disposing);
    }
}

/// <summary>
/// Interactive animated cosmic timeline bar showing 10 cosmic eras with glowing active pulse.
/// </summary>
public sealed class CosmicTimelineRibbon : Control
{
    private readonly System.Windows.Forms.Timer _pulseTimer;
    private float _pulse;
    private int _count = 10;
    private int _selectedIndex;
    private string[] _labels = Array.Empty<string>();
    private Color[] _colors = Array.Empty<Color>();

    public event Action<int>? EpochClicked;

    public CosmicTimelineRibbon()
    {
        DoubleBuffered = true;
        Cursor = Cursors.Hand;
        Height = 76;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);

        _pulseTimer = new System.Windows.Forms.Timer { Interval = 40 };
        _pulseTimer.Tick += (_, _) =>
        {
            if (!Visible)
                return;
            _pulse += 0.12f;
            Invalidate();
        };
        _pulseTimer.Start();
    }

    public void Configure(string[] shortLabels, Color[] colors)
    {
        _labels = shortLabels;
        _colors = colors;
        _count = Math.Max(1, shortLabels.Length);
        Invalidate();
    }

    public void SetSelectedIndex(int index)
    {
        _selectedIndex = Math.Clamp(index, 0, Math.Max(0, _count - 1));
        Invalidate();
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (_count <= 1 || Width <= 80)
            return;

        var pad = 42f;
        var span = Width - pad * 2f;
        var ratio = Math.Clamp((e.X - pad) / span, 0f, 1f);
        var idx = (int)Math.Round(ratio * (_count - 1));
        SetSelectedIndex(idx);
        EpochClicked?.Invoke(idx);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(AtlasTheme.CardBg);

        if (_count <= 0 || Width <= 80)
            return;

        var pad = 42f;
        var y = 30f;
        var span = Width - pad * 2f;
        var step = _count > 1 ? span / (_count - 1) : 0f;

        // Track gradient line
        using (var trackBrush = new LinearGradientBrush(
                   new PointF(pad, y), new PointF(Width - pad, y),
                   AtlasTheme.QuestionColor, AtlasTheme.HypothesisColor))
        using (var trackPen = new Pen(trackBrush, 4f))
        {
            trackPen.StartCap = LineCap.Round;
            trackPen.EndCap = LineCap.Round;
            g.DrawLine(trackPen, pad, y, Width - pad, y);
        }

        // Epoch nodes
        for (var i = 0; i < _count; i++)
        {
            var cx = pad + i * step;
            var accent = i < _colors.Length ? _colors[i] : AtlasTheme.TealAccent;
            var isSelected = i == _selectedIndex;

            if (isSelected)
            {
                var haloR = 13f + (float)Math.Sin(_pulse) * 3.2f;
                using var halo = new SolidBrush(Color.FromArgb(60, accent));
                g.FillEllipse(halo, cx - haloR, y - haloR, haloR * 2, haloR * 2);
            }

            var r = isSelected ? 8.5f : 5.5f;
            using var fill = new SolidBrush(isSelected ? accent : AtlasTheme.CardBg);
            using var pen = new Pen(accent, isSelected ? 2.5f : 2f);
            g.FillEllipse(fill, cx - r, y - r, r * 2, r * 2);
            g.DrawEllipse(pen, cx - r, y - r, r * 2, r * 2);

            // Short label underneath
            if (i < _labels.Length)
            {
                using var font = new Font("Segoe UI", isSelected ? 8f : 7.25f, isSelected ? FontStyle.Bold : FontStyle.Regular);
                using var textBrush = new SolidBrush(isSelected ? accent : AtlasTheme.TextMuted);
                var sf = new StringFormat { Alignment = StringAlignment.Center };
                g.DrawString(_labels[i], font, textBrush, new RectangleF(cx - 46, y + 14, 92, 26), sf);
            }
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _pulseTimer.Stop();
            _pulseTimer.Dispose();
        }

        base.Dispose(disposing);
    }
}

/// <summary>
/// Animated logarithmic concentric ring visualizer for the Cosmic Scale Explorer (10^-35 m -> 10^26 m).
/// Smoothly interpolates exponent transitions when the user scrubs scales!
/// </summary>
public sealed class CosmicScaleVisualizer : Control
{
    private readonly System.Windows.Forms.Timer _animTimer;
    private float _displayExponent = -35f;
    private float _targetExponent = -35f;
    private float _angle;
    private string _scaleLabel = "10⁻³⁵ m";
    private string _title = "Planck Uzunluğu";
    private Color _accent = Color.FromArgb(79, 70, 229);

    public CosmicScaleVisualizer()
    {
        DoubleBuffered = true;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);

        _animTimer = new System.Windows.Forms.Timer { Interval = 32 };
        _animTimer.Tick += (_, _) =>
        {
            if (!Visible)
                return;

            var diff = _targetExponent - _displayExponent;
            if (Math.Abs(diff) > 0.05f)
                _displayExponent += diff * 0.16f;
            else
                _displayExponent = _targetExponent;

            _angle += 0.015f;
            Invalidate();
        };
        _animTimer.Start();
    }

    public void SetScale(int exponentMeters, string scaleLabel, string title, Color accent)
    {
        _targetExponent = exponentMeters;
        _scaleLabel = scaleLabel;
        _title = title;
        _accent = accent;
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var rect = ClientRectangle;
        if (rect.Width <= 20 || rect.Height <= 20)
            return;

        // Cosmic background
        var bg1 = AtlasTheme.IsDark ? Color.FromArgb(14, 20, 36) : Color.FromArgb(16, 28, 52);
        var bg2 = AtlasTheme.IsDark ? Color.FromArgb(24, 34, 58) : Color.FromArgb(28, 46, 82);
        using (var bg = new LinearGradientBrush(rect, bg1, bg2, 45f))
            g.FillRectangle(bg, rect);

        var cx = rect.Width * 0.5f;
        var cy = rect.Height * 0.5f;
        var maxR = Math.Min(rect.Width, rect.Height) * 0.44f;

        // Normalized 0..1 across -35..+26 (61 orders of magnitude)
        var norm = Math.Clamp((_displayExponent + 35f) / 61f, 0f, 1f);

        // Animated zooming concentric logarithmic rings
        for (var i = 0; i < 6; i++)
        {
            var ringNorm = (i / 6f + norm * 1.4f) % 1f;
            var r = 14f + ringNorm * maxR;
            var alpha = (int)((1f - ringNorm) * 140);
            using var pen = new Pen(Color.FromArgb(Math.Clamp(alpha, 15, 160), _accent), 1.6f);
            g.DrawEllipse(pen, cx - r, cy - r, r * 2, r * 2);
        }

        // Orbiting marker dot on active ring
        var activeR = 22f + norm * (maxR * 0.65f);
        using (var activePen = new Pen(Color.FromArgb(220, _accent), 2.5f))
            g.DrawEllipse(activePen, cx - activeR, cy - activeR, activeR * 2, activeR * 2);

        var dotX = cx + (float)Math.Cos(_angle) * activeR;
        var dotY = cy + (float)Math.Sin(_angle) * activeR;
        using (var dotBrush = new SolidBrush(Color.White))
            g.FillEllipse(dotBrush, dotX - 4f, dotY - 4f, 8f, 8f);

        // Center glowing core
        using (var corePath = new GraphicsPath())
        {
            corePath.AddEllipse(cx - 26, cy - 26, 52, 52);
            using var coreBrush = new PathGradientBrush(corePath)
            {
                CenterColor = Color.FromArgb(140, _accent),
                SurroundColors = new[] { Color.Transparent }
            };
            g.FillPath(coreBrush, corePath);
        }

        // Center exponent text
        using var expFont = new Font("Segoe UI", 13f, FontStyle.Bold);
        using var titleFont = new Font("Segoe UI", 8.5f, FontStyle.Regular);
        using var white = new SolidBrush(Color.White);
        using var muted = new SolidBrush(Color.FromArgb(200, 220, 245));
        var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };

        g.DrawString(_scaleLabel, expFont, white, new RectangleF(10, cy - 24, rect.Width - 20, 26), sf);
        g.DrawString(_title, titleFont, muted, new RectangleF(10, cy + 4, rect.Width - 20, 22), sf);

        // Bottom order-of-magnitude bar
        var barW = rect.Width - 40f;
        var barY = rect.Height - 16f;
        using var barBg = new Pen(Color.FromArgb(55, 255, 255, 255), 4f) { StartCap = LineCap.Round, EndCap = LineCap.Round };
        using var barFg = new Pen(_accent, 4f) { StartCap = LineCap.Round, EndCap = LineCap.Round };
        g.DrawLine(barBg, 20, barY, 20 + barW, barY);
        g.DrawLine(barFg, 20, barY, 20 + Math.Max(6, barW * norm), barY);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _animTimer.Stop();
            _animTimer.Dispose();
        }

        base.Dispose(disposing);
    }
}

/// <summary>
/// Smoothly animated glowing circular discovery progress ring for the Report & Summary view.
/// </summary>
public sealed class CosmicProgressRing : Control
{
    private readonly System.Windows.Forms.Timer _timer;
    private float _targetCompletedPct;
    private float _targetInProgressPct;
    private float _displayCompletedPct;
    private float _displayInProgressPct;
    private string _subtitle = "Keşif";

    public CosmicProgressRing()
    {
        DoubleBuffered = true;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);

        _timer = new System.Windows.Forms.Timer { Interval = 24 };
        _timer.Tick += (_, _) =>
        {
            if (!Visible)
                return;

            var d1 = _targetCompletedPct - _displayCompletedPct;
            var d2 = _targetInProgressPct - _displayInProgressPct;
            if (Math.Abs(d1) < 0.25f && Math.Abs(d2) < 0.25f)
            {
                _displayCompletedPct = _targetCompletedPct;
                _displayInProgressPct = _targetInProgressPct;
                _timer.Stop();
            }
            else
            {
                _displayCompletedPct += d1 * 0.16f;
                _displayInProgressPct += d2 * 0.16f;
            }

            Invalidate();
        };
    }

    public void SetProgress(int completed, int inProgress, int total, string subtitle = "Tamamlanma")
    {
        _subtitle = subtitle;
        if (total <= 0)
        {
            _targetCompletedPct = 0f;
            _targetInProgressPct = 0f;
        }
        else
        {
            _targetCompletedPct = Math.Clamp(completed * 100f / total, 0f, 100f);
            _targetInProgressPct = Math.Clamp(inProgress * 100f / total, 0f, 100f - _targetCompletedPct);
        }

        _timer.Start();
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(AtlasTheme.CardBg);

        var size = Math.Min(Width, Height) - 18f;
        if (size <= 24f)
            return;

        var rx = (Width - size) * 0.5f;
        var ry = (Height - size) * 0.5f;
        var ringRect = new RectangleF(rx, ry, size, size);

        using (var trackPen = new Pen(AtlasTheme.IsDark ? Color.FromArgb(46, 58, 82) : Color.FromArgb(226, 232, 240), 9f))
            g.DrawEllipse(trackPen, ringRect);

        var startAngle = -90f;
        var completedSweep = _displayCompletedPct / 100f * 360f;
        var inProgSweep = _displayInProgressPct / 100f * 360f;

        if (inProgSweep > 0.5f)
        {
            using var progPen = new Pen(AtlasTheme.ConceptColor, 9f) { StartCap = LineCap.Round, EndCap = LineCap.Round };
            g.DrawArc(progPen, ringRect, startAngle + completedSweep, inProgSweep);
        }

        if (completedSweep > 0.5f)
        {
            using var grad = new LinearGradientBrush(ringRect, AtlasTheme.EvidenceColor, AtlasTheme.TealAccent, 45f);
            using var donePen = new Pen(grad, 9f) { StartCap = LineCap.Round, EndCap = LineCap.Round };
            g.DrawArc(donePen, ringRect, startAngle, completedSweep);
        }

        var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
        using var valFont = new Font("Segoe UI", Math.Max(11f, size * 0.17f), FontStyle.Bold);
        using var subFont = new Font("Segoe UI", 7.75f, FontStyle.Regular);
        using var valBrush = new SolidBrush(AtlasTheme.TextPrimary);
        using var subBrush = new SolidBrush(AtlasTheme.TextMuted);

        g.DrawString($"%{Math.Round(_displayCompletedPct):0}", valFont, valBrush, new RectangleF(rx, ry + size * 0.25f, size, size * 0.32f), sf);
        g.DrawString(_subtitle, subFont, subBrush, new RectangleF(rx, ry + size * 0.56f, size, size * 0.24f), sf);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _timer.Stop();
            _timer.Dispose();
        }

        base.Dispose(disposing);
    }
}

/// <summary>
/// Interactive horizontal cosmic journey stepper for Exploration Paths (RoutesView).
/// Displays completed, active/pulsing, and upcoming steps; click a node to select it.
/// </summary>
public sealed class CosmicRouteStepper : Control
{
    public sealed record StepVisual(Guid NodeId, int Order, string ShortTitle, bool IsCompleted, bool IsInProgress);

    private readonly System.Windows.Forms.Timer _pulseTimer;
    private float _pulse;
    private IReadOnlyList<StepVisual> _steps = Array.Empty<StepVisual>();
    private int _nextActiveIndex = -1;

    public event Action<int>? StepClicked;

    public CosmicRouteStepper()
    {
        DoubleBuffered = true;
        Cursor = Cursors.Hand;
        Height = 56;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);

        _pulseTimer = new System.Windows.Forms.Timer { Interval = 45 };
        _pulseTimer.Tick += (_, _) =>
        {
            if (!Visible || _steps.Count == 0)
                return;
            _pulse += 0.14f;
            Invalidate();
        };
        _pulseTimer.Start();
    }

    public void SetSteps(IReadOnlyList<StepVisual> steps)
    {
        _steps = steps;
        _nextActiveIndex = -1;
        for (var i = 0; i < steps.Count; i++)
        {
            if (!steps[i].IsCompleted)
            {
                _nextActiveIndex = i;
                break;
            }
        }

        Invalidate();
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (_steps.Count == 0 || Width <= 60)
            return;

        if (_steps.Count == 1)
        {
            StepClicked?.Invoke(0);
            return;
        }

        var pad = 34f;
        var span = Width - pad * 2f;
        var ratio = Math.Clamp((e.X - pad) / span, 0f, 1f);
        var idx = (int)Math.Round(ratio * (_steps.Count - 1));
        StepClicked?.Invoke(idx);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(AtlasTheme.CardBg);

        if (_steps.Count == 0 || Width <= 60)
            return;

        var pad = 34f;
        var y = 21f;
        var span = Width - pad * 2f;
        var stepX = _steps.Count > 1 ? span / (_steps.Count - 1) : 0f;

        // Draw connecting track segments
        for (var i = 0; i < _steps.Count - 1; i++)
        {
            var x1 = pad + i * stepX;
            var x2 = pad + (i + 1) * stepX;
            var segColor = _steps[i].IsCompleted
                ? AtlasTheme.EvidenceColor
                : (AtlasTheme.IsDark ? Color.FromArgb(55, 68, 92) : Color.FromArgb(203, 213, 225));
            using var pen = new Pen(segColor, 3.5f) { StartCap = LineCap.Round, EndCap = LineCap.Round };
            g.DrawLine(pen, x1, y, x2, y);
        }

        var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
        for (var i = 0; i < _steps.Count; i++)
        {
            var s = _steps[i];
            var cx = _steps.Count == 1 ? Width * 0.5f : pad + i * stepX;
            var isCurrent = i == _nextActiveIndex;

            if (isCurrent)
            {
                var haloR = 13.5f + (float)Math.Sin(_pulse) * 2.8f;
                using var halo = new SolidBrush(Color.FromArgb(55, AtlasTheme.TealAccent));
                g.FillEllipse(halo, cx - haloR, y - haloR, haloR * 2, haloR * 2);
            }

            var r = isCurrent ? 10f : 8.5f;
            var fill = s.IsCompleted
                ? AtlasTheme.EvidenceColor
                : isCurrent
                    ? AtlasTheme.TealAccent
                    : s.IsInProgress
                        ? AtlasTheme.ConceptColor
                        : AtlasTheme.CardBg;
            var border = s.IsCompleted
                ? AtlasTheme.EvidenceColor
                : isCurrent
                    ? AtlasTheme.TealAccent
                    : AtlasTheme.TextMuted;

            using var fillBrush = new SolidBrush(fill);
            using var borderPen = new Pen(border, 2f);
            g.FillEllipse(fillBrush, cx - r, y - r, r * 2, r * 2);
            g.DrawEllipse(borderPen, cx - r, y - r, r * 2, r * 2);

            using var numFont = new Font("Segoe UI", 7.5f, FontStyle.Bold);
            using var numBrush = new SolidBrush(s.IsCompleted || isCurrent || s.IsInProgress ? Color.White : AtlasTheme.TextMuted);
            g.DrawString(s.IsCompleted ? "✓" : s.Order.ToString(), numFont, numBrush, new RectangleF(cx - r, y - r, r * 2, r * 2), sf);

            using var lblFont = new Font("Segoe UI", 7.25f, isCurrent ? FontStyle.Bold : FontStyle.Regular);
            using var lblBrush = new SolidBrush(isCurrent ? AtlasTheme.TealAccent : AtlasTheme.TextMuted);
            var labelText = s.ShortTitle.Length <= 15 ? s.ShortTitle : s.ShortTitle[..14] + "…";
            g.DrawString(labelText, lblFont, lblBrush, new RectangleF(cx - 48, y + 13, 96, 18), sf);
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _pulseTimer.Stop();
            _pulseTimer.Dispose();
        }

        base.Dispose(disposing);
    }
}

/// <summary>
/// Visual head-to-head evidence & source balance bar for Hypothesis Comparison.
/// </summary>
public sealed class CosmicEvidenceBalanceBar : Control
{
    private string _leftName = "1. Hipotez";
    private string _rightName = "2. Hipotez";
    private int _leftSupport;
    private int _leftChallenge;
    private int _leftSources;
    private int _rightSupport;
    private int _rightChallenge;
    private int _rightSources;

    public CosmicEvidenceBalanceBar()
    {
        DoubleBuffered = true;
        Height = 46;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
    }

    public void SetComparison(
        string leftName, int leftSupport, int leftChallenge, int leftSources,
        string rightName, int rightSupport, int rightChallenge, int rightSources)
    {
        _leftName = leftName;
        _leftSupport = leftSupport;
        _leftChallenge = leftChallenge;
        _leftSources = leftSources;
        _rightName = rightName;
        _rightSupport = rightSupport;
        _rightChallenge = rightChallenge;
        _rightSources = rightSources;
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(AtlasTheme.CardBg);

        var rect = ClientRectangle;
        if (rect.Width < 200)
            return;

        using (var borderPen = new Pen(AtlasTheme.BorderMuted, 1f))
            g.DrawRectangle(borderPen, 0, 0, rect.Width - 1, rect.Height - 1);

        var leftScore = Math.Max(1, _leftSupport * 2 + _leftSources);
        var rightScore = Math.Max(1, _rightSupport * 2 + _rightSources);
        var leftRatio = (float)leftScore / (leftScore + rightScore);

        var pad = 14f;
        var barY = 26f;
        var barW = rect.Width - pad * 2f;
        var splitX = pad + barW * Math.Clamp(leftRatio, 0.18f, 0.82f);

        using var leftFont = new Font("Segoe UI", 8.25f, FontStyle.Bold);
        using var leftBrush = new SolidBrush(AtlasTheme.ConceptColor);
        using var rightBrush = new SolidBrush(AtlasTheme.HypothesisColor);
        using var mutedBrush = new SolidBrush(AtlasTheme.TextMuted);

        var leftCaption = $"◀ {Short(_leftName)}  •  ✓ {_leftSupport} destek  |  ⚠ {_leftChallenge} sorgu  |  📚 {_leftSources} kaynak";
        var rightCaption = $"📚 {_rightSources} kaynak  |  ⚠ {_rightChallenge} sorgu  |  ✓ {_rightSupport} destek  •  {Short(_rightName)} ▶";

        g.DrawString(leftCaption, leftFont, leftBrush, pad, 5f);
        var rightSf = new StringFormat { Alignment = StringAlignment.Far };
        g.DrawString(rightCaption, leftFont, rightBrush, new RectangleF(pad, 5f, barW, 18f), rightSf);

        // Balance bar
        using (var lBar = new SolidBrush(AtlasTheme.ConceptColor))
        using (var rBar = new SolidBrush(AtlasTheme.HypothesisColor))
        {
            g.FillRectangle(lBar, pad, barY, Math.Max(8f, splitX - pad - 2f), 10f);
            g.FillRectangle(rBar, splitX + 2f, barY, Math.Max(8f, pad + barW - splitX - 2f), 10f);
        }

        // Center divider mark
        using var divPen = new Pen(AtlasTheme.CardBg, 2f);
        g.DrawLine(divPen, pad + barW * 0.5f, barY - 2f, pad + barW * 0.5f, barY + 12f);
    }

    private static string Short(string text) => text.Length <= 26 ? text : text[..25] + "…";
}
