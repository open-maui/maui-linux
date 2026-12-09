// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using Microsoft.Maui.Graphics;
using SkiaSharp;

namespace Microsoft.Maui.Platform;

/// <summary>
/// A view that displays indicators for a collection of items.
/// Used to show page indicators for CarouselView or similar controls.
/// </summary>
public class SkiaIndicatorView : SkiaView
{
    private int _count = 0;
    private int _position = 0;

    // SKColor fields for rendering
    private SKColor _indicatorColorSK = SkiaTheme.IndicatorUnselectedSK;
    private SKColor _selectedIndicatorColorSK = SkiaTheme.PrimarySK;
    private SKColor _borderColorSK = SkiaTheme.Gray600SK;

    // MAUI Color backing fields
    private Color _indicatorColor = Color.FromRgb(180, 180, 180);
    private Color _selectedIndicatorColor = Color.FromRgb(33, 150, 243);
    private Color _borderColor = Color.FromRgb(100, 100, 100);

    /// <summary>
    /// Gets or sets the number of indicators to display.
    /// </summary>
    public int Count
    {
        get => _count;
        set
        {
            if (_count != value)
            {
                _count = Math.Max(0, value);
                if (_position >= _count)
                {
                    _position = Math.Max(0, _count - 1);
                }
                InvalidateMeasure();
                Invalidate();
            }
        }
    }

    /// <summary>
    /// Gets or sets the selected position.
    /// </summary>
    public int Position
    {
        get => _position;
        set
        {
            int newValue = Math.Clamp(value, 0, Math.Max(0, _count - 1));
            if (_position != newValue)
            {
                _position = newValue;
                Invalidate();
                PositionChanged?.Invoke(this, EventArgs.Empty);
            }
        }
    }

    /// <summary>
    /// Raised when <see cref="Position"/> changes, by code or because an indicator was
    /// clicked (the handlers report a click to the virtual view's Position, as MAUI's
    /// platform page controls do).
    /// </summary>
    public event EventHandler? PositionChanged;

    /// <summary>
    /// Gets or sets the indicator color.
    /// </summary>
    public Color IndicatorColor
    {
        get => _indicatorColor;
        set
        {
            _indicatorColor = value;
            _indicatorColorSK = value.ToSKColor();
            Invalidate();
        }
    }

    /// <summary>
    /// Gets or sets the selected indicator color.
    /// </summary>
    public Color SelectedIndicatorColor
    {
        get => _selectedIndicatorColor;
        set
        {
            _selectedIndicatorColor = value;
            _selectedIndicatorColorSK = value.ToSKColor();
            Invalidate();
        }
    }

    /// <summary>
    /// Gets or sets the indicator size.
    /// </summary>
    public double IndicatorSize { get; set; } = 10.0;

    /// <summary>
    /// Gets or sets the selected indicator size.
    /// </summary>
    public double SelectedIndicatorSize { get; set; } = 10.0;

    /// <summary>
    /// Gets or sets the spacing between indicators.
    /// </summary>
    public double IndicatorSpacing { get; set; } = 8.0;

    /// <summary>
    /// Gets or sets the indicator shape (MAUI's IndicatorView.IndicatorsShape, plus OpenMaui's
    /// RoundedSquare and Diamond).
    /// </summary>
    public SkiaIndicatorShape IndicatorShape { get; set; } = SkiaIndicatorShape.Circle;

    /// <summary>
    /// Gets or sets whether indicators should have a border.
    /// </summary>
    public bool ShowBorder { get; set; } = false;

    /// <summary>
    /// Gets or sets the border color.
    /// </summary>
    public Color BorderColor
    {
        get => _borderColor;
        set
        {
            _borderColor = value;
            _borderColorSK = value.ToSKColor();
            Invalidate();
        }
    }

    /// <summary>
    /// Gets or sets the border width.
    /// </summary>
    public double BorderWidth { get; set; } = 1.0;

    /// <summary>
    /// Gets or sets the maximum visible indicators.
    /// </summary>
    public int MaximumVisible { get; set; } = 10;

    /// <summary>
    /// Gets or sets whether to hide indicators when count is 1 or less.
    /// </summary>
    public bool HideSingle { get; set; } = true;

    private SkiaView? _templateContent;

    /// <summary>
    /// The view that shows the indicators instead of the drawn ones: the layout of an
    /// IndicatorView.IndicatorTemplate (MAUI's ITemplatedIndicatorView.IndicatorsLayoutOverride),
    /// whose items select their position when tapped. <see langword="null"/> draws the indicators.
    /// </summary>
    public SkiaView? TemplateContent
    {
        get => _templateContent;
        set
        {
            if (ReferenceEquals(_templateContent, value))
                return;
            if (_templateContent is not null)
                RemoveChild(_templateContent);
            _templateContent = value;
            if (value is not null)
                AddChild(value);
            InvalidateMeasure();
            Invalidate();
        }
    }

    protected override Rect ArrangeOverride(Rect bounds)
    {
        if (_templateContent is { IsVisible: true } content)
        {
            var margin = content.Margin;
            var area = new SKRect(
                (float)(bounds.Left + margin.Left),
                (float)(bounds.Top + margin.Top),
                (float)Math.Max(bounds.Left + margin.Left, bounds.Right - margin.Right),
                (float)Math.Max(bounds.Top + margin.Top, bounds.Bottom - margin.Bottom));
            var desired = content.Measure(new Size(area.Width, area.Height));
            content.Arrange(SkiaPage.AlignContent(content, area, desired));
        }
        return bounds;
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        if (_templateContent is { } content)
        {
            if (!content.IsVisible)
                return Size.Zero;
            var margin = content.Margin;
            var size = content.Measure(new Size(
                Math.Max(0, availableSize.Width - margin.HorizontalThickness),
                Math.Max(0, availableSize.Height - margin.VerticalThickness)));
            return new Size(size.Width + margin.HorizontalThickness, size.Height + margin.VerticalThickness);
        }

        if (_count <= 0 || (HideSingle && _count <= 1))
        {
            return Size.Zero;
        }

        int visibleCount = Math.Min(_count, MaximumVisible);
        double totalWidth = visibleCount * IndicatorSize + (visibleCount - 1) * IndicatorSpacing;
        double height = Math.Max(IndicatorSize, SelectedIndicatorSize);

        return new Size(totalWidth, height);
    }

    protected override void OnDraw(SKCanvas canvas, SKRect bounds)
    {
        // A template's views draw themselves, as children.
        if (_templateContent is not null || _count <= 0 || (HideSingle && _count <= 1)) return;

        canvas.Save();
        var skBounds = new SKRect((float)Bounds.Left, (float)Bounds.Top, (float)(Bounds.Left + Bounds.Width), (float)(Bounds.Top + Bounds.Height));
        canvas.ClipRect(skBounds);

        int visibleCount = Math.Min(_count, MaximumVisible);
        float totalWidth = visibleCount * (float)IndicatorSize + (visibleCount - 1) * (float)IndicatorSpacing;
        float startX = (float)(Bounds.Left + Bounds.Width / 2) - totalWidth / 2 + (float)IndicatorSize / 2;
        float centerY = (float)(Bounds.Top + Bounds.Height / 2);

        // Determine visible range if count > MaximumVisible
        int startIndex = 0;
        int endIndex = visibleCount;

        if (_count > MaximumVisible)
        {
            int halfVisible = MaximumVisible / 2;
            startIndex = Math.Max(0, _position - halfVisible);
            endIndex = Math.Min(_count, startIndex + MaximumVisible);
            if (endIndex == _count)
            {
                startIndex = _count - MaximumVisible;
            }
        }

        using var normalPaint = new SKPaint
        {
            Color = _indicatorColorSK,
            Style = SKPaintStyle.Fill,
            IsAntialias = true
        };

        using var selectedPaint = new SKPaint
        {
            Color = _selectedIndicatorColorSK,
            Style = SKPaintStyle.Fill,
            IsAntialias = true
        };

        using var borderPaint = new SKPaint
        {
            Color = _borderColorSK,
            Style = SKPaintStyle.Stroke,
            StrokeWidth = (float)BorderWidth,
            IsAntialias = true
        };

        for (int i = startIndex; i < endIndex; i++)
        {
            int visualIndex = i - startIndex;
            float x = startX + visualIndex * ((float)IndicatorSize + (float)IndicatorSpacing);
            bool isSelected = i == _position;

            var paint = isSelected ? selectedPaint : normalPaint;
            float size = isSelected ? (float)SelectedIndicatorSize : (float)IndicatorSize;

            DrawIndicator(canvas, x, centerY, size, paint, borderPaint);
        }

        canvas.Restore();
    }

    private void DrawIndicator(SKCanvas canvas, float x, float y, float size, SKPaint fillPaint, SKPaint borderPaint)
    {
        float radius = size / 2;

        switch (IndicatorShape)
        {
            case SkiaIndicatorShape.Circle:
                canvas.DrawCircle(x, y, radius, fillPaint);
                if (ShowBorder)
                {
                    canvas.DrawCircle(x, y, radius, borderPaint);
                }
                break;

            case SkiaIndicatorShape.Square:
                var rect = new SKRect(x - radius, y - radius, x + radius, y + radius);
                canvas.DrawRect(rect, fillPaint);
                if (ShowBorder)
                {
                    canvas.DrawRect(rect, borderPaint);
                }
                break;

            case SkiaIndicatorShape.RoundedSquare:
                var roundRect = new SKRect(x - radius, y - radius, x + radius, y + radius);
                float cornerRadius = radius * 0.3f;
                canvas.DrawRoundRect(roundRect, cornerRadius, cornerRadius, fillPaint);
                if (ShowBorder)
                {
                    canvas.DrawRoundRect(roundRect, cornerRadius, cornerRadius, borderPaint);
                }
                break;

            case SkiaIndicatorShape.Diamond:
                using (var path = new SKPath())
                {
                    path.MoveTo(x, y - radius);
                    path.LineTo(x + radius, y);
                    path.LineTo(x, y + radius);
                    path.LineTo(x - radius, y);
                    path.Close();
                    canvas.DrawPath(path, fillPaint);
                    if (ShowBorder)
                    {
                        canvas.DrawPath(path, borderPaint);
                    }
                }
                break;
        }
    }

    public override SkiaView? HitTest(float x, float y)
    {
        if (!IsVisible || !Bounds.Contains(x, y)) return null;

        // A template's views take their own taps (each selects its position).
        if (_templateContent is not null)
            return base.HitTest(x, y);

        // Check if click is on an indicator
        if (_count > 0)
        {
            int visibleCount = Math.Min(_count, MaximumVisible);
            float totalWidth = visibleCount * (float)IndicatorSize + (visibleCount - 1) * (float)IndicatorSpacing;
            float startX = (float)(Bounds.Left + Bounds.Width / 2) - totalWidth / 2;

            int startIndex = 0;
            if (_count > MaximumVisible)
            {
                int halfVisible = MaximumVisible / 2;
                startIndex = Math.Max(0, _position - halfVisible);
                if (startIndex + MaximumVisible > _count)
                {
                    startIndex = _count - MaximumVisible;
                }
            }

            for (int i = 0; i < visibleCount; i++)
            {
                float indicatorX = startX + i * ((float)IndicatorSize + (float)IndicatorSpacing);
                if (x >= indicatorX && x <= indicatorX + (float)IndicatorSize)
                {
                    return this;
                }
            }
        }

        return null;
    }

    public override void OnPointerPressed(PointerEventArgs e)
    {
        if (!IsEnabled || _count <= 0 || _templateContent is not null) return;

        // Calculate which indicator was clicked
        int visibleCount = Math.Min(_count, MaximumVisible);
        float totalWidth = visibleCount * (float)IndicatorSize + (visibleCount - 1) * (float)IndicatorSpacing;
        float startX = (float)(Bounds.Left + Bounds.Width / 2) - totalWidth / 2;

        int startIndex = 0;
        if (_count > MaximumVisible)
        {
            int halfVisible = MaximumVisible / 2;
            startIndex = Math.Max(0, _position - halfVisible);
            if (startIndex + MaximumVisible > _count)
            {
                startIndex = _count - MaximumVisible;
            }
        }

        float relativeX = e.X - startX;
        int visualIndex = (int)(relativeX / (IndicatorSize + IndicatorSpacing));

        if (visualIndex >= 0 && visualIndex < visibleCount)
        {
            Position = startIndex + visualIndex;
            e.Handled = true;
        }

        base.OnPointerPressed(e);
    }
}
