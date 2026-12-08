using System.Windows;
using System.Windows.Media;
using LogicSimulator.Core.Models;

namespace LogicSimulator.Controls;

/// <summary>
/// Единая палитра и кисти для отрисовки вентилей. У каждого типа элемента
/// свой акцентный цвет, поэтому формы визуально различаются не только силуэтом.
/// </summary>
public static class GateVisualStyle
{
    private static readonly Dictionary<GateType, Color> AccentColors = new()
    {
        [GateType.Input] = Color.FromRgb(0x42, 0xA5, 0xF5),
        [GateType.Output] = Color.FromRgb(0xFF, 0xCA, 0x28),
        [GateType.And] = Color.FromRgb(0x26, 0xC6, 0xDA),
        [GateType.Or] = Color.FromRgb(0xFF, 0xA7, 0x26),
        [GateType.Not] = Color.FromRgb(0xEC, 0x40, 0x7A),
        [GateType.Xor] = Color.FromRgb(0xAB, 0x47, 0xBC),
        [GateType.Nand] = Color.FromRgb(0x66, 0xBB, 0x6A),
        [GateType.Nor] = Color.FromRgb(0xFF, 0x70, 0x43)
    };

    private static readonly Dictionary<GateType, SolidColorBrush> AccentBrushes =
        AccentColors.ToDictionary(pair => pair.Key, pair => Freeze(new SolidColorBrush(pair.Value)));

    private static readonly Dictionary<GateType, SolidColorBrush> BodyBrushes = AccentColors
        .ToDictionary(
            pair => pair.Key,
            pair => Freeze(new SolidColorBrush(Color.FromArgb(0x36, pair.Value.R, pair.Value.G, pair.Value.B))));

    private static readonly Dictionary<GateType, Pen> BodyPens = AccentBrushes
        .ToDictionary(pair => pair.Key, pair => Freeze(new Pen(pair.Value, 2.1)));

    private static readonly Dictionary<GateType, Pen> LeadPens = AccentColors
        .ToDictionary(
            pair => pair.Key,
            pair => Freeze(new Pen(
                Freeze(new SolidColorBrush(Color.FromArgb(0xBE, pair.Value.R, pair.Value.G, pair.Value.B))),
                1.4)));

    private static readonly SolidColorBrush SignalHigh = Freeze(new SolidColorBrush(Color.FromRgb(0x66, 0xBB, 0x6A)));
    private static readonly SolidColorBrush SignalLow = Freeze(new SolidColorBrush(Color.FromRgb(0xEF, 0x53, 0x50)));
    private static readonly SolidColorBrush SignalUnknown = Freeze(new SolidColorBrush(Color.FromRgb(0x9E, 0x9E, 0x9E)));
    private static readonly SolidColorBrush UnknownSurface = Freeze(new SolidColorBrush(Color.FromRgb(0x3E, 0x3E, 0x42)));
    private static readonly SolidColorBrush NameBrush = Freeze(new SolidColorBrush(Color.FromRgb(0xD8, 0xD8, 0xD8)));
    private static readonly SolidColorBrush WhiteBrush = Freeze(new SolidColorBrush(Colors.White));

    public static Color AccentColor(GateType type) =>
        AccentColors.TryGetValue(type, out var color) ? color : Colors.Gray;

    public static string AccentHex(GateType type)
    {
        var color = AccentColor(type);
        return $"#{color.R:X2}{color.G:X2}{color.B:X2}";
    }

    public static Brush AccentBrush(GateType type) =>
        AccentBrushes.TryGetValue(type, out var brush) ? brush : Brushes.Gray;

    public static Brush BodyBrush(GateType type) =>
        BodyBrushes.TryGetValue(type, out var brush) ? brush : Brushes.Transparent;

    public static Pen BodyPen(GateType type) =>
        BodyPens.TryGetValue(type, out var pen) ? pen : new Pen(Brushes.Gray, 2.1);

    public static Pen LeadPen(GateType type) =>
        LeadPens.TryGetValue(type, out var pen) ? pen : new Pen(Brushes.Gray, 1.4);

    public static Brush SignalBrush(bool? signal) => signal switch
    {
        true => SignalHigh,
        false => SignalLow,
        _ => SignalUnknown
    };

    public static Brush NameBrushValue => NameBrush;

    /// <summary>Тёмная подложка для неопределённого сигнала: серый текст остаётся читаемым.</summary>
    public static Brush UnknownSurfaceBrush => UnknownSurface;

    public static Brush ValueTextBrush(bool? signal) =>
        signal.HasValue ? WhiteBrush : SignalUnknown;

    private static T Freeze<T>(T freezable) where T : Freezable
    {
        freezable.Freeze();
        return freezable;
    }
}
