using System.Windows.Media;

namespace Encore.Theming;

public enum Ambience { None, Snow, Embers, Bubbles, Petals }

public sealed record Theme(
    string Id, string Name, string Note, Ambience Ambience,
    Color Base, Color Raised, Color Line, Color Text, Color Muted, Color Faint, Color Accent, Color OnAccent)
{
    public bool Snowy => Ambience == Ambience.Snow;

    public static IReadOnlyList<Theme> All { get; } =
    [
        Define("encore", "Encore", "Ink and vermilion", Ambience.None,
            "#15181F", "#1F232C", "#2F3541", "#F0EEE8", "#A9ACB5", "#737885", "#FF6B4A", "#1F0C06"),
        Define("winter", "Winter", "Snow settles on everything", Ambience.Snow,
            "#0F1C2F", "#192B45", "#2A4364", "#F3F9FF", "#AEC4DC", "#7690AE", "#9EDCFF", "#06243B"),
        Define("heroic", "Heroic", "Crimson, gold and embers", Ambience.Embers,
            "#1C1114", "#2A1A1E", "#452B2F", "#FCF2E5", "#C9AEA4", "#94766F", "#F5B83D", "#2A1700"),
        Define("slurp", "Slurp", "Deep teal with bubbles", Ambience.Bubbles,
            "#0A1C20", "#122B30", "#21464D", "#EAFBF7", "#9FC8C5", "#699593", "#3FE0C5", "#00241E"),
        Define("blossom", "Blossom", "Plum dusk, falling petals", Ambience.Petals,
            "#21151E", "#31202D", "#4D3547", "#FFF1F6", "#D1AEC0", "#9A778A", "#FF9DBB", "#350F20"),
        Define("daylight", "Daylight", "Bright paper, no effects", Ambience.None,
            "#F3F0E9", "#FFFFFF", "#D9D3C7", "#1D1B18", "#5C5850", "#857F74", "#D0432A", "#FFFFFF")
    ];

    public static Theme Find(string id) => All.FirstOrDefault(theme => theme.Id == id) ?? All[DateTime.Today.Month is 12 or 1 ? 1 : 0];

    private static Theme Define(string id, string name, string note, Ambience ambience, params string[] colors)
    {
        var c = colors.Select(value => (Color)ColorConverter.ConvertFromString(value)).ToArray();
        return new Theme(id, name, note, ambience, c[0], c[1], c[2], c[3], c[4], c[5], c[6], c[7]);
    }
}
