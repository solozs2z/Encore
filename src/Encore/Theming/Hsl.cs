using System.Windows.Media;

namespace Encore.Theming;

public static class Hsl
{
    public static (double Hue, double Saturation, double Lightness) From(Color color)
    {
        double r = color.R / 255d, g = color.G / 255d, b = color.B / 255d;
        var max = Math.Max(r, Math.Max(g, b));
        var min = Math.Min(r, Math.Min(g, b));
        var lightness = (max + min) / 2;
        var range = max - min;
        if (range < 1e-6)
            return (0, 0, lightness);
        var saturation = lightness > 0.5 ? range / (2 - max - min) : range / (max + min);
        var hue = max == r ? (g - b) / range + (g < b ? 6 : 0) : max == g ? (b - r) / range + 2 : (r - g) / range + 4;
        return (hue * 60, saturation, lightness);
    }

    public static Color To(double hue, double saturation, double lightness)
    {
        var chroma = (1 - Math.Abs(2 * lightness - 1)) * saturation;
        var section = hue / 60 % 6;
        var second = chroma * (1 - Math.Abs(section % 2 - 1));
        var (r, g, b) = section switch
        {
            < 1 => (chroma, second, 0d),
            < 2 => (second, chroma, 0d),
            < 3 => (0d, chroma, second),
            < 4 => (0d, second, chroma),
            < 5 => (second, 0d, chroma),
            _ => (chroma, 0d, second)
        };
        var offset = lightness - chroma / 2;
        return Color.FromRgb(Channel(r + offset), Channel(g + offset), Channel(b + offset));
    }

    public static double Luminance(Color color)
    {
        static double Linear(byte value)
        {
            var channel = value / 255d;
            return channel <= 0.04045 ? channel / 12.92 : Math.Pow((channel + 0.055) / 1.055, 2.4);
        }
        return 0.2126 * Linear(color.R) + 0.7152 * Linear(color.G) + 0.0722 * Linear(color.B);
    }

    private static byte Channel(double value) => (byte)Math.Round(Math.Clamp(value, 0, 1) * 255);
}
