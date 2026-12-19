namespace Armada.Core.Services.Secrets
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Net;
    using System.Text;
    using System.Text.Encodings.Web;
    using System.Text.Json;

    /// <summary>
    /// The texts under which a delivered value can turn up in output (AG-8.7): the value, each line of one that has several, and
    /// their JSON, URL, HTML, hex and base64 forms. Base64 is matched at every alignment, so a value encoded inside a longer text
    /// is found, and as the wrapped lines that the usual tools print. Pure.
    /// </summary>
    public static class DeliveredSecretForms
    {
        #region Public-Members

        /// <summary>
        /// Shortest value that can be a secret. A shorter one would be cut out of ordinary text.
        /// </summary>
        public const int MinLength = 8;

        #endregion

        #region Private-Members

        // Every line of a longer value is matched as it is. Its first lines get all encoded forms too.
        private const int _MaxEncodedLines = 200;
        private static readonly JsonSerializerOptions _Relaxed = new JsonSerializerOptions { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
        private static readonly int[] _WrapWidths = { 64, 76 };

        #endregion

        #region Public-Methods

        /// <summary>
        /// Every form of a value.
        /// </summary>
        /// <param name="value">The value.</param>
        /// <returns>The forms, each at least <see cref="MinLength"/> characters long, without repeats.</returns>
        /// <exception cref="ArgumentNullException">Thrown when value is null.</exception>
        public static IReadOnlyCollection<string> Of(string value)
        {
            ArgumentNullException.ThrowIfNull(value);
            HashSet<string> forms = new HashSet<string>(StringComparer.Ordinal);
            string unix = value.Replace("\r\n", "\n", StringComparison.Ordinal);
            foreach (string whole in new[] { value, value.Trim(), unix, unix.Trim(), unix.Replace("\n", "\r\n", StringComparison.Ordinal) })
            {
                AddEncoded(forms, whole);
                AddWrapped(forms, whole);
            }

            string[] lines = unix.Split('\n');
            if (lines.Length > 1)
            {
                int encoded = 0;
                foreach (string line in lines.Select(l => l.Trim()).Where(l => l.Length >= MinLength && !IsMarker(l)))
                {
                    if (encoded++ < _MaxEncodedLines) AddEncoded(forms, line);
                    else Add(forms, line);
                }
            }

            return forms;
        }

        #endregion

        #region Internal-Methods

        /// <summary>
        /// The value as one text in each of its encodings, without the parts it falls into.
        /// </summary>
        internal static HashSet<string> Encodings(string text)
        {
            HashSet<string> forms = new HashSet<string>(StringComparer.Ordinal);
            AddEncoded(forms, text);
            return forms;
        }

        /// <summary>
        /// Its base64 as the usual tools wrap it, one list of lines for each width.
        /// </summary>
        internal static IEnumerable<List<string>> Wrapped(string text)
        {
            string encoded = Convert.ToBase64String(Encoding.UTF8.GetBytes(text));
            foreach (int width in _WrapWidths)
            {
                if (encoded.Length <= width) continue;
                List<string> lines = new List<string>();
                for (int at = 0; at < encoded.Length; at += width) lines.Add(encoded.Substring(at, Math.Min(width, encoded.Length - at)));
                yield return lines;
            }
        }

        /// <summary>
        /// Whether a line is the first or last of a PEM block, which are the same in every key.
        /// </summary>
        internal static bool IsMarker(string line)
        {
            return line.StartsWith("-----", StringComparison.Ordinal) && line.EndsWith("-----", StringComparison.Ordinal);
        }

        #endregion

        #region Private-Methods

        private static void Add(HashSet<string> forms, string form)
        {
            if (form.Length >= MinLength && !String.IsNullOrWhiteSpace(form)) forms.Add(form);
        }

        private static void AddEncoded(HashSet<string> forms, string text)
        {
            if (text.Length < MinLength) return;
            Add(forms, text);
            string relaxed = Json(text, _Relaxed);
            foreach (string once in new[] { Json(text, null), relaxed, relaxed.Replace("/", "\\/", StringComparison.Ordinal) })
            {
                Add(forms, once);
                Add(forms, Json(once, null));
                Add(forms, Json(once, _Relaxed));
            }

            string escaped = Uri.EscapeDataString(text);
            string unreserved = escaped.Replace("%21", "!", StringComparison.Ordinal).Replace("%27", "'", StringComparison.Ordinal).Replace("%28", "(", StringComparison.Ordinal)
                .Replace("%29", ")", StringComparison.Ordinal).Replace("%2A", "*", StringComparison.Ordinal);
            string form = WebUtility.UrlEncode(text);
            foreach (string url in new[] { escaped, unreserved, form, escaped.Replace("%20", "+", StringComparison.Ordinal) })
            {
                Add(forms, url);
                Add(forms, LowerEscapes(url));
            }

            Add(forms, WebUtility.HtmlEncode(text));
            byte[] bytes = Encoding.UTF8.GetBytes(text);
            Add(forms, Convert.ToHexString(bytes));
            Add(forms, Convert.ToHexString(bytes).ToLowerInvariant());
            AddBase64(forms, bytes);
        }

        // The characters of the encoding that the value alone decides, when it starts at each of the three places in a group.
        private static void AddBase64(HashSet<string> forms, byte[] bytes)
        {
            for (int offset = 0; offset < 3; offset++)
            {
                byte[] shifted = new byte[offset + bytes.Length];
                bytes.CopyTo(shifted, offset);
                int start = offset == 0 ? 0 : offset + 1;
                int end = shifted.Length * 8 / 6;
                string encoded = Convert.ToBase64String(shifted).Substring(start, end - start);
                AddAlphabets(forms, encoded);
            }

            AddAlphabets(forms, Convert.ToBase64String(bytes));
            AddAlphabets(forms, Convert.ToBase64String(bytes).TrimEnd('='));
        }

        private static void AddAlphabets(HashSet<string> forms, string encoded)
        {
            Add(forms, encoded);
            Add(forms, encoded.Replace('+', '-').Replace('/', '_'));
        }

        private static void AddWrapped(HashSet<string> forms, string text)
        {
            foreach (string line in Wrapped(text).SelectMany(lines => lines)) Add(forms, line);
        }

        private static string Json(string text, JsonSerializerOptions? options)
        {
            string quoted = JsonSerializer.Serialize(text, options);
            return quoted.Substring(1, quoted.Length - 2);
        }

        private static string LowerEscapes(string url)
        {
            char[] characters = url.ToCharArray();
            for (int i = 0; i + 2 < characters.Length; i++)
            {
                if (characters[i] != '%') continue;
                characters[i + 1] = Char.ToLowerInvariant(characters[i + 1]);
                characters[i + 2] = Char.ToLowerInvariant(characters[i + 2]);
            }

            return new string(characters);
        }

        #endregion
    }
}
