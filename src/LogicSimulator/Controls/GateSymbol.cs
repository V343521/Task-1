using System.Globalization;
using System.Windows;
using System.Windows.Media;
using LogicSimulator.Core.Models;

namespace LogicSimulator.Controls;

/// <summary>
/// Рисует стандартный символ логического элемента (ANSI-подобный):
/// AND/NAND — D-образный корпус, OR/NOR/XOR — изогнутый, NOT — треугольник,
/// IN — переключатель, OUT — лампа-индикатор. У каждого типа свой акцентный цвет.
/// </summary>
public sealed class GateSymbol : FrameworkElement
{
    private static readonly Geometry AndBody = Freeze(Geometry.Parse(
        "M 8,9 L 36,9 C 52,9 58,16 58,25 C 58,34 52,41 36,41 L 8,41 Z"));

    private static readonly Geometry OrBody = Freeze(Geometry.Parse(
        "M 8,9 C 24,9 40,14 58,25 C 40,36 24,41 8,41 C 14,33 14,17 8,9 Z"));

    private static readonly Geometry NotBody = Freeze(Geometry.Parse(
        "M 14,9 L 52,25 L 14,41 Z"));

    private static readonly Geometry XorArc = Freeze(Geometry.Parse(
        "M 2,10 C 8,17 8,33 2,40"));

    private static readonly Typeface NameTypeface = new(
        new FontFamily("Segoe UI"),
        FontStyles.Normal,
        FontWeights.SemiBold,
        FontStretches.Normal);

    private static readonly Typeface ValueTypeface = new(
        new FontFamily("Segoe UI"),
        FontStyles.Normal,
        FontWeights.Bold,
        FontStretches.Normal);

    public static readonly DependencyProperty ElementTypeProperty = DependencyProperty.Register(
        nameof(ElementType),
        typeof(GateType),
        typeof(GateSymbol),
        new FrameworkPropertyMetadata(GateType.And, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty SignalProperty = DependencyProperty.Register(
        nameof(Signal),
        typeof(bool?),
        typeof(GateSymbol),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty InputStateProperty = DependencyProperty.Register(
        nameof(InputState),
        typeof(bool),
        typeof(GateSymbol),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty ElementNameProperty = DependencyProperty.Register(
        nameof(ElementName),
        typeof(string),
        typeof(GateSymbol),
        new FrameworkPropertyMetadata(string.Empty, FrameworkPropertyMetadataOptions.AffectsRender));

    public GateType ElementType
    {
        get => (GateType)GetValue(ElementTypeProperty);
        set => SetValue(ElementTypeProperty, value);
    }

    public bool? Signal
    {
        get => (bool?)GetValue(SignalProperty);
        set => SetValue(SignalProperty, value);
    }

    public bool InputState
    {
        get => (bool)GetValue(InputStateProperty);
        set => SetValue(InputStateProperty, value);
    }

    public string ElementName
    {
        get => (string)GetValue(ElementNameProperty);
        set => SetValue(ElementNameProperty, value);
    }

    protected override void OnRender(DrawingContext drawingContext)
    {
        base.OnRender(drawingContext);

        if (ActualWidth < 20 || ActualHeight < 20)
        {
            return;
        }

        var type = ElementType;
        var accentPen = GateVisualStyle.BodyPen(type);
        var bodyBrush = GateVisualStyle.BodyBrush(type);
        var signal = type == GateType.Input ? InputState : Signal;

        DrawLeads(drawingContext, type);

        switch (type)
        {
            case GateType.Input:
                DrawInput(drawingContext, signal, accentPen, bodyBrush);
                break;

            case GateType.Output:
                DrawOutput(drawingContext, signal, accentPen, bodyBrush);
                break;

            default:
                DrawGate(drawingContext, type, accentPen, bodyBrush);
                break;
        }

        DrawTexts(drawingContext, type, signal);
    }

    private static void DrawLeads(DrawingContext dc, GateType type)
    {
        var pen = GateVisualStyle.LeadPen(type);

        if (type == GateType.Input)
        {
            dc.DrawLine(pen, new Point(58, 25), new Point(66, 25));
            return;
        }

        if (type == GateType.Output)
        {
            dc.DrawLine(pen, new Point(4, 25), new Point(22, 25));
            return;
        }

        var bodyLeft = type is GateType.And or GateType.Nand ? 8 : 12;

        if (type == GateType.Not)
        {
            dc.DrawLine(pen, new Point(4, 25), new Point(14, 25));
        }
        else
        {
            dc.DrawLine(pen, new Point(4, 16), new Point(bodyLeft, 16));
            dc.DrawLine(pen, new Point(4, 34), new Point(bodyLeft, 34));
        }

        switch (type)
        {
            case GateType.Nand:
            case GateType.Nor:
                // Пузырёк уже доходит до выходного порта.
                break;
            case GateType.Not:
                dc.DrawLine(pen, new Point(61.5, 25), new Point(66, 25));
                break;
            default:
                dc.DrawLine(pen, new Point(58, 25), new Point(66, 25));
                break;
        }
    }

    private static void DrawGate(
        DrawingContext dc,
        GateType type,
        Pen pen,
        Brush bodyBrush)
    {
        var body = type switch
        {
            GateType.Not => NotBody,
            GateType.Or or GateType.Nor or GateType.Xor => OrBody,
            _ => AndBody
        };

        dc.DrawGeometry(bodyBrush, pen, body);

        if (type == GateType.Xor)
        {
            dc.DrawGeometry(null, pen, XorArc);
        }

        switch (type)
        {
            case GateType.Not:
                dc.DrawEllipse(bodyBrush, pen, new Point(57, 25), 4.5, 4.5);
                break;
            case GateType.Nand:
            case GateType.Nor:
                dc.DrawEllipse(bodyBrush, pen, new Point(62, 25), 4, 4);
                break;
        }
    }

    private void DrawInput(DrawingContext dc, bool? signal, Pen pen, Brush bodyBrush)
    {
        dc.DrawRoundedRectangle(bodyBrush, pen, new Rect(8, 14, 50, 22), 10, 10);

        var leadPen = new Pen(GateVisualStyle.AccentBrush(GateType.Input), 1.4);
        dc.DrawLine(leadPen, new Point(18, 25), new Point(48, 25));

        var knobX = signal == true ? 44 : 20;
        var knobCenter = new Point(knobX, 25);
        dc.DrawEllipse(GateVisualStyle.SignalBrush(signal), pen, knobCenter, 7, 7);
        DrawCenteredText(
            dc,
            signal == true ? "1" : "0",
            ValueTypeface,
            9,
            knobCenter,
            14,
            GateVisualStyle.ValueTextBrush(signal));
    }

    private void DrawOutput(DrawingContext dc, bool? signal, Pen pen, Brush bodyBrush)
    {
        var center = new Point(35, 28);
        var lampBrush = signal.HasValue ? GateVisualStyle.SignalBrush(signal) : GateVisualStyle.UnknownSurfaceBrush;
        dc.DrawEllipse(bodyBrush, pen, center, 13, 13);
        dc.DrawEllipse(lampBrush, null, center, 9, 9);

        // Короткий «цоколь» лампы.
        dc.DrawLine(pen, new Point(35, 15), new Point(35, 10));
        dc.DrawLine(pen, new Point(30, 10), new Point(40, 10));

        DrawCenteredText(
            dc,
            SignalText(signal),
            ValueTypeface,
            11,
            center,
            18,
            GateVisualStyle.ValueTextBrush(signal));
    }

    /// <summary>
    /// Подписи: имя над корпусом, значение — по оптическому центру корпуса.
    /// Для треугольника NOT используется центр масс (x ≈ 27), иначе значение
    /// прижимается к основанию и кажется смещённым.
    /// </summary>
    private void DrawTexts(DrawingContext dc, GateType type, bool? signal)
    {
        var label = string.IsNullOrWhiteSpace(ElementName) ? type.ShortLabel() : ElementName;
        var nameCenterX = type == GateType.Output ? 35 : 33;

        DrawCenteredText(
            dc,
            label,
            NameTypeface,
            8.4,
            new Point(nameCenterX, 5.6),
            64,
            GateVisualStyle.NameBrushValue);

        if (type is GateType.Input or GateType.Output)
        {
            return;
        }

        var (valueCenterX, valueFontSize) = type switch
        {
            GateType.Not => (27.0, 12.0),
            GateType.Or or GateType.Nor or GateType.Xor => (31.0, 13.5),
            _ => (33.0, 14.0)
        };

        DrawCenteredText(
            dc,
            SignalText(signal),
            ValueTypeface,
            valueFontSize,
            new Point(valueCenterX, 25.2),
            30,
            GateVisualStyle.ValueTextBrush(signal));
    }

    private static string SignalText(bool? signal) => signal switch
    {
        true => "1",
        false => "0",
        _ => "X"
    };

    private void DrawCenteredText(
        DrawingContext dc,
        string text,
        Typeface typeface,
        double fontSize,
        Point center,
        double maxWidth,
        Brush brush)
    {
        if (string.IsNullOrEmpty(text))
        {
            return;
        }

        var dpi = VisualTreeHelper.GetDpi(this).PixelsPerDip;
        var formatted = new FormattedText(
            text,
            CultureInfo.CurrentUICulture,
            FlowDirection.LeftToRight,
            typeface,
            fontSize,
            brush,
            dpi)
        {
            MaxTextWidth = maxWidth,
            MaxLineCount = 1,
            TextAlignment = TextAlignment.Left,
            Trimming = TextTrimming.CharacterEllipsis
        };

        // Центрируем по реальным границам глифов, а не по строке FormattedText:
        // у разных символов разная высота и боковые пробелы, из-за чего
        // текст «уезжал» относительно центра корпуса.
        var bounds = formatted.BuildGeometry(new Point(0, 0)).Bounds;
        if (bounds.IsEmpty || bounds.Width <= 0 || bounds.Height <= 0)
        {
            return;
        }

        var origin = new Point(
            center.X - (bounds.Left + bounds.Width / 2),
            center.Y - (bounds.Top + bounds.Height / 2));

        dc.DrawText(formatted, origin);
    }

    private static T Freeze<T>(T freezable) where T : Freezable
    {
        freezable.Freeze();
        return freezable;
    }
}
