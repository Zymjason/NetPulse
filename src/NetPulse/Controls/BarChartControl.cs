using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;
using Brush = System.Windows.Media.Brush;
using Color = System.Windows.Media.Color;
using SolidColorBrush = System.Windows.Media.SolidColorBrush;
using Rect = System.Windows.Rect;
using Point = System.Windows.Point;
using Pen = System.Windows.Media.Pen;
using LinearGradientBrush = System.Windows.Media.LinearGradientBrush;

namespace NetPulse.Controls;

/// <summary>Horizontal bars used by the daily / monthly statistics views.</summary>
public sealed class BarChartControl : FrameworkElement
{
    private readonly DrawingVisual _visual = new();

    public BarChartControl()
    {
        AddVisualChild(_visual);
        AddLogicalChild(_visual);
    }

    protected override int VisualChildrenCount => 1;
    protected override Visual GetVisualChild(int index) => _visual;

    public static readonly DependencyProperty BarsProperty = DependencyProperty.Register(
        nameof(Bars), typeof(IReadOnlyList<(string label, double rx, double tx)>), typeof(BarChartControl),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender, (d, _) => ((BarChartControl)d).InvalidateVisual()));

    public IReadOnlyList<(string label, double rx, double tx)>? Bars
    {
        get => (IReadOnlyList<(string label, double rx, double tx)>?)GetValue(BarsProperty);
        set => SetValue(BarsProperty, value);
    }

    private static readonly Brush RxBrush = Freeze(new SolidColorBrush(Color.FromRgb(0x22, 0xD3, 0xEE)));
    private static readonly Brush TxBrush = Freeze(new SolidColorBrush(Color.FromRgb(0x3D, 0xDC, 0x97)));
    private static readonly Brush LabelBrush = Freeze(new SolidColorBrush(Color.FromRgb(0x7D, 0x8C, 0xA8)));
    private static readonly Brush ValueBrush = Freeze(new SolidColorBrush(Color.FromRgb(0xC7, 0xD4, 0xE8)));
    private static readonly Color GridColor = Color.FromArgb(0x24, 0x5B, 0x7B, 0xA6);

    private static Brush Freeze(Brush b)
    {
        b.Freeze();
        return b;
    }

    protected override void OnRender(DrawingContext dc)
    {
        base.OnRender(dc);
        double w = ActualWidth, h = ActualHeight;
        var bars = Bars;
        if (w < 10 || h < 10 || bars == null || bars.Count == 0) return;

        double max = 1;
        foreach (var b in bars) max = Math.Max(max, Math.Max(b.rx, b.tx));
        max *= 1.05;

        // Reserve a little room at the top for the in-bar value labels of the widest bar.
        double topPad = 18;
        double rowH = Math.Max(14, Math.Min(44, (h - topPad - 8) / bars.Count));
        double barH = Math.Max(4, rowH * 0.30);
        double dpi = VisualTreeHelper.GetDpi(this).PixelsPerDip;
        var typeface = new Typeface("Microsoft YaHei UI");

        for (int i = 0; i < bars.Count; i++)
        {
            var (label, rx, tx) = bars[i];
            double y = topPad + i * rowH;
            if (y + rowH > h) break;
            var lbl = new FormattedText(label, System.Globalization.CultureInfo.CurrentUICulture, System.Windows.FlowDirection.LeftToRight, typeface, 11, LabelBrush, dpi);
            dc.DrawText(lbl, new Point(0, y + rowH / 2 - lbl.Height / 2));
            double x0 = Math.Max(72, lbl.Width + 10);
            double avail = w - x0 - 4;
            double rxW = Math.Max(0, Math.Min(1, rx / max) * avail);
            double txW = Math.Max(0, Math.Min(1, tx / max) * avail);
            double baseY = y + rowH / 2;
            dc.DrawRoundedRectangle(RxBrush, null, new Rect(x0, baseY - barH / 2 - barH - 1, rxW, barH), 2, 2);
            dc.DrawRoundedRectangle(TxBrush, null, new Rect(x0, baseY + 1, txW, barH), 2, 2);

            string text = $"↓{Services.ByteFormat.Format(rx)}  ↑{Services.ByteFormat.Format(tx)}";
            var val = new FormattedText(text, System.Globalization.CultureInfo.CurrentUICulture, System.Windows.FlowDirection.LeftToRight, typeface, 10.5, ValueBrush, dpi);
            double valueY = baseY - val.Height / 2;
            if (x0 + Math.Max(rxW, txW) + 8 + val.Width < w)
            {
                dc.DrawText(val, new Point(x0 + Math.Max(rxW, txW) + 8, valueY));
            }
            else
            {
                // Bars are wide enough to cover the label: draw the values inside the bar instead.
                double insideW = Math.Min(Math.Max(rxW, txW), val.Width + 16);
                var inside = new FormattedText(text, System.Globalization.CultureInfo.CurrentUICulture, System.Windows.FlowDirection.LeftToRight,
                    typeface, 10.5, Freeze(new SolidColorBrush(Color.FromArgb(0xE6, 0x0B, 0x11, 0x20))), dpi);
                if (insideW > inside.Width + 12)
                {
                    dc.DrawText(inside, new Point(x0 + insideW - inside.Width - 8, valueY));
                }
            }
        }

        // Legend
        var legendFont = new Typeface("Microsoft YaHei UI");
        var dl = new FormattedText("↓ 下载", System.Globalization.CultureInfo.CurrentUICulture, System.Windows.FlowDirection.LeftToRight, legendFont, 10, RxBrush, dpi);
        var ul = new FormattedText("↑ 上传", System.Globalization.CultureInfo.CurrentUICulture, System.Windows.FlowDirection.LeftToRight, legendFont, 10, TxBrush, dpi);
        var panel = new Rect(w - dl.Width - ul.Width - 28, h - 18, dl.Width + ul.Width + 24, 14);
        dc.DrawRoundedRectangle(Freeze(new SolidColorBrush(Color.FromArgb(0xC0, 0x0F, 0x17, 0x2A))), null, panel, 3, 3);
        dc.DrawText(dl, new Point(panel.X + 6, panel.Y + 1));
        dc.DrawText(ul, new Point(panel.X + 12 + dl.Width, panel.Y + 1));
    }
}

