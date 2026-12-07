using System.Reflection;
using QuestPDF.Drawing;

namespace RentFlow.Infrastructure.Pdf;

internal static class PdfFonts
{
    /// <summary>"Noto Sans" when the embedded fonts were found, otherwise QuestPDF's built-in "Lato".</summary>
    public static string Family { get; private set; } = "Lato";

    /// <summary>Registers the TTF files embedded in this assembly (Pdf/Fonts/*.ttf). Safe to call more than once.</summary>
    public static void Register()
    {
        var assembly = typeof(PdfFonts).Assembly;
        var registered = false;

        foreach (var name in assembly.GetManifestResourceNames().Where(n => n.EndsWith(".ttf", StringComparison.OrdinalIgnoreCase)))
        {
            using var stream = assembly.GetManifestResourceStream(name);
            if (stream is null) continue;

            FontManager.RegisterFont(stream);
            registered = true;
        }

        if (registered) Family = "Noto Sans";
    }
}