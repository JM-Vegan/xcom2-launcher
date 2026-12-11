using System;
using System.Text;
using System.Text.RegularExpressions;

namespace XCOM2Launcher.Helper
{
    internal static class TextConverters
    {
        public static string GetRtfEscapedString(string s)
        {
            var sb = new StringBuilder();

            foreach (var c in s)
            {
                if (c == '\\' || c == '{' || c == '}')
                {
                    // \, { and } are RTF control chars and need to be escaped
                    sb.Append(@"\" + c);
                }
                else sb.Append(c);
            }

            return sb.ToString();
        }

        internal static string RTFEvaluator(Match match)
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

        // <summary>
        // Processes the input string translating all unicode characters to RTF format using different fonts for different languages.
        // This is necessary because the usual default fonts does not support CJK characters so they are not correctly displayed in Wine/Proton.
        // Output: Complete RTF string with header and font table.
        // </summary>
        public static string ConvertUnicodeToRTF(string s)
        {
            var sb = new StringBuilder();

            const string RTFHeader = @"{\rtf1\ansi\deff0{\fonttbl" +
                    @"{\f0\fnil\fcharset0 Segoe UI;}{\f1\fnil\fcharset134 Microsoft YaHei;}" +
                    @"{\f2\fnil\fcharset129 Malgun Gothic;}}\fs18\f0 ";

            int currentLang = 0; // 0 = Segoe UI; 1 = Microsoft YaHei; 2 = Malgun Gothic    

            // Inserts a space after every 7 CJK characters to avoid line breaking issues.
            int charCount = 0;
            void InsertSpace()
            {
                if (charCount >= 6)
                {
                    sb.Append(@" ");
                    charCount = 0;
                }
                else charCount++;
            }

            foreach (var c in s)
            {
                if (c <= 0x7f) // Latin characters
                {
                    if (currentLang != 0)
                    {
                        sb.Append(@"\f0 ");
                        currentLang = 0;
                    }
                    sb.Append(c);
                }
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
                else if ((c >= 0x3000 && c <= 0x30FF) || // Hiragana, Katakana y puntuación CJK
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
                                sb.Append("+"); // o \u8226? (•)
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
                            default: // Other stars, diamonds and decorative symbols (✦, ✧, ❖, ⭐, etc.)
                                sb.Append(@"\u9670?"); // ◆ Black Diamond (or \u9733? for ★)
                                break;
                        }
                    }
                    else
                    {
                        sb.Append(@"\u" + (short)c + "?");
                        InsertSpace();
                    }
                }
                else if (c > 0x7f)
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

            return $"{RTFHeader}{sb.ToString()}}}";
        }
    }
}
