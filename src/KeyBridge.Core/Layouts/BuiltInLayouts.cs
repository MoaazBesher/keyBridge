using KeyBridge.Core.Models;

namespace KeyBridge.Core.Layouts;

/// <summary>
/// Provides built-in physical keyboard layout profiles verified against Windows keyboard drivers.
/// </summary>
public static class BuiltInLayouts
{
    public const string EnglishUsId = "en-US";
    public const string EnglishGbId = "en-GB";
    public const string Arabic101Id = "ar-101";
    public const string Arabic102Id = "ar-102";

    public static LayoutProfile EnglishUs { get; } = CreateEnglishUs();
    public static LayoutProfile EnglishGb { get; } = CreateEnglishGb();
    public static LayoutProfile Arabic101 { get; } = CreateArabic101();
    public static LayoutProfile Arabic102 { get; } = CreateArabic102();

    public static IReadOnlyList<LayoutProfile> All { get; } =
    [
        EnglishUs,
        Arabic101,
        Arabic102,
        EnglishGb
    ];

    private static void AddPair(Dictionary<PhysicalKey, string> map, ushort vk, string unshifted, string shifted)
    {
        if (!string.IsNullOrEmpty(unshifted))
        {
            map[new PhysicalKey(vk, false)] = unshifted;
        }
        if (!string.IsNullOrEmpty(shifted))
        {
            map[new PhysicalKey(vk, true)] = shifted;
        }
    }

    private static LayoutProfile CreateEnglishUs()
    {
        var map = new Dictionary<PhysicalKey, string>();

        // Number row
        AddPair(map, 0xC0, "`", "~");
        AddPair(map, 0x31, "1", "!");
        AddPair(map, 0x32, "2", "@");
        AddPair(map, 0x33, "3", "#");
        AddPair(map, 0x34, "4", "$");
        AddPair(map, 0x35, "5", "%");
        AddPair(map, 0x36, "6", "^");
        AddPair(map, 0x37, "7", "&");
        AddPair(map, 0x38, "8", "*");
        AddPair(map, 0x39, "9", "(");
        AddPair(map, 0x30, "0", ")");
        AddPair(map, 0xBD, "-", "_");
        AddPair(map, 0xBB, "=", "+");

        // Top letter row
        AddPair(map, 0x51, "q", "Q");
        AddPair(map, 0x57, "w", "W");
        AddPair(map, 0x45, "e", "E");
        AddPair(map, 0x52, "r", "R");
        AddPair(map, 0x54, "t", "T");
        AddPair(map, 0x59, "y", "Y");
        AddPair(map, 0x55, "u", "U");
        AddPair(map, 0x49, "i", "I");
        AddPair(map, 0x4F, "o", "O");
        AddPair(map, 0x50, "p", "P");
        AddPair(map, 0xDB, "[", "{");
        AddPair(map, 0xDD, "]", "}");
        AddPair(map, 0xDC, "\\", "|");

        // Home row
        AddPair(map, 0x41, "a", "A");
        AddPair(map, 0x53, "s", "S");
        AddPair(map, 0x44, "d", "D");
        AddPair(map, 0x46, "f", "F");
        AddPair(map, 0x47, "g", "G");
        AddPair(map, 0x48, "h", "H");
        AddPair(map, 0x4A, "j", "J");
        AddPair(map, 0x4B, "k", "K");
        AddPair(map, 0x4C, "l", "L");
        AddPair(map, 0xBA, ";", ":");
        AddPair(map, 0xDE, "'", "\"");

        // Bottom row
        AddPair(map, 0x5A, "z", "Z");
        AddPair(map, 0x58, "x", "X");
        AddPair(map, 0x43, "c", "C");
        AddPair(map, 0x56, "v", "V");
        AddPair(map, 0x42, "b", "B");
        AddPair(map, 0x4E, "n", "N");
        AddPair(map, 0x4D, "m", "M");
        AddPair(map, 0xBC, ",", "<");
        AddPair(map, 0xBE, ".", ">");
        AddPair(map, 0xBF, "/", "?");

        return new LayoutProfile(
            EnglishUsId,
            "English (US)",
            "en-US",
            "00000409",
            0x0409,
            isRightToLeft: false,
            map,
            isBuiltIn: true);
    }

    private static LayoutProfile CreateEnglishGb()
    {
        var map = new Dictionary<PhysicalKey, string>(EnglishUs.KeyMap);
        AddPair(map, 0x32, "2", "\"");
        AddPair(map, 0x33, "3", "£");
        AddPair(map, 0xDE, "'", "@");
        AddPair(map, 0xDC, "#", "~");
        AddPair(map, 0xC0, "`", "¬");

        return new LayoutProfile(
            EnglishGbId,
            "English (UK)",
            "en-GB",
            "00000809",
            0x0809,
            isRightToLeft: false,
            map,
            isBuiltIn: true);
    }

    private static LayoutProfile CreateArabic101()
    {
        var map = new Dictionary<PhysicalKey, string>();

        // Number row (verified against Windows kbda1.dll via ToUnicodeEx)
        AddPair(map, 0xC0, "ذ", "\u0651"); // Shadda
        AddPair(map, 0x31, "1", "!");
        AddPair(map, 0x32, "2", "@");
        AddPair(map, 0x33, "3", "#");
        AddPair(map, 0x34, "4", "$");
        AddPair(map, 0x35, "5", "%");
        AddPair(map, 0x36, "6", "^");
        AddPair(map, 0x37, "7", "&");
        AddPair(map, 0x38, "8", "*");
        AddPair(map, 0x39, "9", ")");
        AddPair(map, 0x30, "0", "(");
        AddPair(map, 0xBD, "-", "_");
        AddPair(map, 0xBB, "=", "+");

        // Top letter row
        AddPair(map, 0x51, "ض", "\u064E"); // Fatha
        AddPair(map, 0x57, "ص", "\u064B"); // Fathatan
        AddPair(map, 0x45, "ث", "\u064F"); // Damma
        AddPair(map, 0x52, "ق", "\u064C"); // Dammatan
        AddPair(map, 0x54, "ف", "لإ");
        AddPair(map, 0x59, "غ", "إ");
        AddPair(map, 0x55, "ع", "\u2018"); // Left single quotation mark
        AddPair(map, 0x49, "ه", "\u00F7"); // Division sign
        AddPair(map, 0x4F, "خ", "\u00D7"); // Multiplication sign
        AddPair(map, 0x50, "ح", "\u061B"); // Arabic semicolon
        AddPair(map, 0xDB, "ج", "<");
        AddPair(map, 0xDD, "د", ">");
        AddPair(map, 0xDC, "\\", "|");

        // Home row
        AddPair(map, 0x41, "ش", "\u0650"); // Kasra
        AddPair(map, 0x53, "س", "\u064D"); // Kasratan
        AddPair(map, 0x44, "ي", "]");
        AddPair(map, 0x46, "ب", "[");
        AddPair(map, 0x47, "ل", "لأ");
        AddPair(map, 0x48, "ا", "أ");
        AddPair(map, 0x4A, "ت", "\u0640"); // Tatweel
        AddPair(map, 0x4B, "ن", "\u060C"); // Arabic comma
        AddPair(map, 0x4C, "م", "/");
        AddPair(map, 0xBA, "ك", ":");
        AddPair(map, 0xDE, "ط", "\"");

        // Bottom row
        AddPair(map, 0x5A, "ئ", "~");
        AddPair(map, 0x58, "ء", "\u0652"); // Sukun
        AddPair(map, 0x43, "ؤ", "}");
        AddPair(map, 0x56, "ر", "{");
        AddPair(map, 0x42, "لا", "لآ");
        AddPair(map, 0x4E, "ى", "آ");
        AddPair(map, 0x4D, "ة", "\u2019"); // Right single quotation mark
        AddPair(map, 0xBC, "و", ",");
        AddPair(map, 0xBE, "ز", ".");
        AddPair(map, 0xBF, "ظ", "\u061F"); // Arabic question mark

        return new LayoutProfile(
            Arabic101Id,
            "Arabic (101)",
            "ar-SA",
            "00000401",
            0x0401,
            isRightToLeft: true,
            map,
            isBuiltIn: true);
    }

    private static LayoutProfile CreateArabic102()
    {
        var map = new Dictionary<PhysicalKey, string>(Arabic101.KeyMap);
        AddPair(map, 0xC0, ">", "<");
        AddPair(map, 0xDB, "ج", "}");
        AddPair(map, 0xDD, "د", "{");
        AddPair(map, 0xDC, "ذ", "\u0651");
        AddPair(map, 0x41, "ش", "\\");
        AddPair(map, 0x43, "ؤ", "\u0650");
        AddPair(map, 0x56, "ر", "\u064D");

        return new LayoutProfile(
            Arabic102Id,
            "Arabic (102)",
            "ar-SA",
            "00010401",
            0x0401,
            isRightToLeft: true,
            map,
            isBuiltIn: true);
    }
}
