using System.Globalization;
using System.Text;

namespace Bomber.Game.Online;

public static class RoomChat
{
    public const int MaxLength = 120;

    public static bool Valid(string text) =>
        !string.IsNullOrWhiteSpace(text) && text.EnumerateRunes().Take(MaxLength + 1).Count() <= MaxLength &&
        !text.EnumerateRunes().Any(r => Rune.GetUnicodeCategory(r) is UnicodeCategory.Control
            or UnicodeCategory.LineSeparator or UnicodeCategory.ParagraphSeparator
            || r.Value is >= 0x202a and <= 0x202e or >= 0x2066 and <= 0x2069);
}
