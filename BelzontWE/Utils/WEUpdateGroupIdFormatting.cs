using System;
using System.Collections.Generic;
using System.Globalization;

namespace BelzontWE.Utils
{
    /// <summary>
    /// Shared hex format/parse for PSL update-group ids (XML + UI).
    /// Write form: <c>0x</c> + 8 uppercase hex digits. Id <c>0</c> is valid.
    /// </summary>
    public static class WEUpdateGroupIdFormatting
    {
        public static string ToXmlHex(uint id) => "0x" + id.ToString("X8", CultureInfo.InvariantCulture);

        public static bool TryParse(string text, out uint id)
        {
            id = 0;
            if (string.IsNullOrWhiteSpace(text)) return false;
            var s = text.Trim();
            if (s.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
                s = s.Substring(2);
            if (s.Length == 0 || s.Length > 8) return false;
            return uint.TryParse(s, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out id);
        }

        /// <summary>Parse repeating XML values; skip invalid; dedupe preserving first-seen order.</summary>
        public static uint[] ParseMany(string[] texts)
        {
            if (texts == null || texts.Length == 0) return Array.Empty<uint>();
            var result = new List<uint>(texts.Length);
            for (int i = 0; i < texts.Length; i++)
            {
                if (!TryParse(texts[i], out var id)) continue;
                if (result.Contains(id)) continue;
                result.Add(id);
            }
            return result.Count == 0 ? Array.Empty<uint>() : result.ToArray();
        }

        public static string[] FormatMany(uint[] ids)
        {
            if (ids == null || ids.Length == 0) return Array.Empty<string>();
            var result = new string[ids.Length];
            for (int i = 0; i < ids.Length; i++)
                result[i] = ToXmlHex(ids[i]);
            return result;
        }
    }
}
