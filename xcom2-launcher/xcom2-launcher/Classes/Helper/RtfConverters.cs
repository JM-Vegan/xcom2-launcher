using System;
using System.Text;
using System.Text.RegularExpressions;

namespace XCOM2Launcher.Helper
{
    internal static class RtfConverters
    {
        private static readonly Regex BbCodeTagsRegex = new Regex(@"(?<!\\\\)\[(/?)([^\[\]]+)(?<!\\\\)\]");
        private static readonly Regex LineBreaksRegex = new Regex(@"(?:\r\n|\r|\n)");

        // RTF control chars (\, { and }) need to be escaped.
        internal static string GetEscapedString(string s)
        {
            var sb = new StringBuilder();

            foreach (var c in s)
            {
                if (c == '\\' || c == '{' || c == '}')
                {
                    sb.Append(@"\" + c);
                }
                else sb.Append(c);
            }

            return sb.ToString();
        }

        internal static string ReplaceLinebreaks(string s)
        {
            s = LineBreaksRegex.Replace(s, @"\par ");
            return s;
        }

        private static string ReplaceBbCodeTag(Match match)
        {
            String output;
            if (match.Groups[2].Value.StartsWith("url"))
            {
                if (match.Groups[1].Value == "/")
                {
                    return @"}}}";
                }
                else if (match.Groups[2].Value.Length > 3 && match.Groups[2].Value[3] == '=')
                {
                    return @"{\field{\*\fldinst{HYPERLINK """ + match.Groups[2].Value.Substring(4) + @"""}}{\fldrslt{\ul ";
                }
                else
                {
                    return @"{{{";
                }
            }
            else
            {
                switch (match.Groups[2].Value)
                {
                    case "h1":
                        output = @"{\fs20 \b ";
                        break;
                    case "strike":
                        output = @"{\strike ";
                        break;
                    case "b":
                        output = @"{\b ";
                        break;
                    case "i":
                        output = @"{\i ";
                        break;
                    case "u":
                        output = @"{\ul ";
                        break;
                    default:
                        output = "";
                        break;
                }
            }
            if (output != "" && match.Groups[1].Value == "/")
                output = "}";
            return output;
        }

        internal static string ReplaceBbCodeTags(string s)
        {
            s = BbCodeTagsRegex.Replace(s, ReplaceBbCodeTag);
            return s;
        }

        // In Windows, fallback fonts are seamlessly used for special characters.
        // So no special processing for them in RTF (only the usual).
        internal static string ConvertUnicodeCharsWindows(string s)
        {
            var sb = new StringBuilder();

            foreach (var c in s)
            {
                if (c <= 0x7f)
                    sb.Append(c);  // Latin characters
                else
                    // In RTF, every char above 7-bit ASCII needs to be escaped.
                    sb.Append(@"\u" + (short)c + "?");
            }

            return sb.ToString();
        }

        // Processes the input string translating all unicode characters to RTF format
        // using different fonts for different languages or character sets.
        // This is necessary because the usual default fonts does not support CJK characters well,
        // and are not correctly displayed in Wine/Proton.
        internal static string ConvertUnicodeCharsWine(string s)
        {
            // 0 = Latin; 1 = Chinese, Japanese, bullets, dingbats...; 2 = Korean    
            int currentLang = 0;

            var sb = new StringBuilder();

            // Inserts a small space after every "maxCharCount" number of CJK characters to avoid line breaking issues.
            int charCount = 1, maxCharCount = 5;
            void InsertSpace()
            {
                if (charCount >= maxCharCount)
                {
                    sb.Append(@"{\fs1  }"); // There are two spaces in the string.
                    charCount = 1;
                }
                else charCount++;
            }

            foreach (var c in s)
            {
                // Latin characters.
                if (c <= 0x7f)
                {
                    if (currentLang != 0)
                    {
                        sb.Append(@"\f0 ");
                        currentLang = 0;
                    }
                    sb.Append(c);
                }
                // Skiping variation selectors, which are used to select emoji variants and are not needed in RTF.
                else if (c >= 0xFE00 && c <= 0xFE0F || c == 0x200D)
                {
                    continue;
                }
                // New 32 bits emojis.
                else if (char.IsHighSurrogate(c))
                {
                    sb.Append(@"\u8226?"); // • Bullet replaces (📜, 🎮, 🔧...)
                }
                else if (char.IsLowSurrogate(c))
                {
                    continue; // Ignoring second 32 bits emoji half
                }
                // Korean.
                else if ((c >= 0xAC00) && (c <= 0xD7AF) || // Hangul Syllables
                         (c >= 0x1100) && (c <= 0x11FF) || // Hangul Jamo
                         (c >= 0x3130) && (c <= 0x318F))   // Hangul Compatibility Jamo
                {
                    if (currentLang != 2)
                    {
                        sb.Append(@"\f2 ");
                        currentLang = 2;
                    }
                    sb.Append(@"\u" + (short)c + "?");
                    InsertSpace();
                }
                // Chinese, Japanese and special characters.
                else if ((c == 0x203B) ||                // Reference mark (※)
                         (c >= 0x3000 && c <= 0x30FF) || // Hiragana, Katakana y puntuación CJK
                         (c >= 0x31F0 && c <= 0x31FF) || // Katakana Phonetic Extensions
                         (c >= 0x3400 && c <= 0x4DBF) || // CJK Extension A
                         (c >= 0x4E00 && c <= 0x9FFF) || // CJK Unified Ideographs
                         (c >= 0xF900 && c <= 0xFAFF) || // CJK Compatibility Ideographs
                         (c >= 0xFF00 && c <= 0xFFEF) || // Fullwidth ASCII y Halfwidth Katakana
                         (c >= 0x2190 && c <= 0x27BF) || // Arrows, geometric shapes, stars and symbols
                         (c >= 0x2B00 && c <= 0x2BFF))   // Additional diamonds, stars and arrows (⭐, ⬥)
                {
                    if (currentLang != 1)
                    {
                        sb.Append(@"\f1 ");
                        currentLang = 1;
                    }
                    
                    if ((c >= 0x2700 && c <= 0x27BF) || (c >= 0x2B00 && c <= 0x2BFF))
                    {
                        // Specific dingbats and modern arrows/stars that are missing in Microsoft YaHei font.
                        switch (c)
                        {
                            case '\u2713': // ✓ Check
                            case '\u2714': // ✔ Check
                                sb.Append("+");
                                break;
                            case '\u2715': // ✕ Cross
                            case '\u2716': // ✖ Cross
                            case '\u2717': // ✗ Cross
                            case '\u2718': // ✘ Cross
                                sb.Append("x");
                                break;
                            case '\u2794': // ➔ Arrow
                            case '\u279C': // ➜ Arrow
                            case '\u27A1': // ➡ Arrow
                            case '\u27A4': // ➤ Arrow
                                sb.Append(@"\u8594?"); // → Standard Arrow
                                break;
                            case '\u2B05': // ⬅ Arrow
                                sb.Append(@"\u8592?"); // ← Standard Arrow
                                break;
                            case '\u2B06': // ⬆ Arrow
                                sb.Append(@"\u8593?"); // ↑ Standard Arrow
                                break;
                            case '\u2B07': // ⬇ Arrow
                                sb.Append(@"\u8595?"); // ↓ Standard Arrow
                                break;
                            default: // Other stars, diamonds and decorative symbols (✦, ✧, ❖, ⭐, etc.)
                                sb.Append(@"\u9733?"); // \u9670? (for ◆ Black Diamond) or \u9733? (for ★)
                                break;
                        }
                    }
                    else
                    {
                        sb.Append(@"\u" + (short)c + "?");
                        InsertSpace();
                    }
                }
                // Everything else.
                else
                {
                    if (currentLang != 0)
                    {
                        sb.Append(@"\f0 ");
                        currentLang = 0;
                    }
                    // In RTF, every char above 7-bit ASCII needs to be escaped.
                    sb.Append(@"\u" + (short)c + "?");
                }
            }

            return sb.ToString();
        }

        internal static string ConvertToRtf(string s)
        {
            var RtfHeader = @"{\rtf1\ansi\deff0";

            if (string.IsNullOrEmpty(s))
                s = string.Empty;
            else
            {
                s = GetEscapedString(s);
                s = ReplaceBbCodeTags(s);
                s = ReplaceLinebreaks(s);

                if (Tools.IsRunningUnderWine)
                {
                    // This are fonts that are available both in Windows and Proton,
                    // and support the necessary character sets:
                    //
                    //  f0 = Microsoft Sans Serif - Selected font for Latin characters
                    //  f1 = Microsoft YaHei - Selected font for Chinese, Japanese, bullets, dingbats...
                    //  f2 = Malgun Gothic - Selected font for Korean

                    RtfHeader = RtfHeader + @"{\fonttbl" +
                        @"{\f0\fnil\fcharset0 Microsoft Sans Serif}" +
                        @"{\f1\fnil\fcharset134 Microsoft YaHei;}" +
                        @"{\f2\fnil\fcharset129 Malgun Gothic;}}\f0 ";

                    s = ConvertUnicodeCharsWine(s);
                }
                else
                    s = ConvertUnicodeCharsWindows(s);
            }

            return $"{RtfHeader}{s}}}";
        }

        // Crude but quick BbCode detector.
        internal static bool HasBbCode(string s)
        {
            if (string.IsNullOrEmpty(s))
            {
                return false;
            }

            // Quick filter for BbCode tags.
            if (s.IndexOf("[/", StringComparison.Ordinal) == -1 &&
                s.IndexOf("[*]", StringComparison.Ordinal) == -1)
            {
                return false;
            }

            return true;
        }

    }
}
