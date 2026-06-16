using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using System.Web;
using Orchard.Services;

namespace Orchard.Core.Common.Services
{
    public class BbcodeFilter : HtmlFilter
    {
        // Matches dangerous URI schemes (javascript:, vbscript:, data:) with optional whitespace.
        private static readonly Regex DangerousSchemePattern = new Regex(
            @"^\s*(javascript|vbscript|data)\s*:", RegexOptions.IgnoreCase | RegexOptions.Compiled);

        public override string ProcessContent(string text, HtmlFilterContext context)
        {
            return BbcodeReplace(text, context);
        }

        private static bool IsSafeUrl(string url)
        {
            if (string.IsNullOrWhiteSpace(url))
                return false;

            return !DangerousSchemePattern.IsMatch(url);
        }

        // Can be moved somewhere else once we have IoC enabled body text filters.
        private static string BbcodeReplace(string text, HtmlFilterContext context)
        {
            if (string.IsNullOrEmpty(text))
                return string.Empty;

            // Optimize code path if nothing to do.
            if (!text.Contains("[url]") && !text.Contains("[img]") && !text.Contains("[url="))
            {
                return text;
            }

            var sb = new StringBuilder(text);
            var index = -1;
            var allIndexes = new List<int>();

            // Process all [url].
            while (-1 != (index = text.IndexOf("[url]", index + 1, StringComparison.Ordinal)))
            {
                allIndexes.Add(index);
            }

            foreach (var start in allIndexes)
            {
                var end = text.IndexOf("[/url]", start, StringComparison.Ordinal);

                if (end == -1)
                {
                    continue;
                }

                var url = text.Substring(start + 5, end - start - 5);

                // substitue [url] by <a>
                sb.Remove(start, end - start + 6);

                if (IsSafeUrl(url))
                {
                    var encodedUrl = HttpUtility.HtmlEncode(url);
                    sb.Insert(start, string.Format("<a href=\"{0}\">{0}</a>", encodedUrl));
                }
                else
                {
                    sb.Insert(start, HttpUtility.HtmlEncode(url));
                }
            }

            // [url={url}]
            index = -1;
            allIndexes.Clear();

            while (-1 != (index = text.IndexOf("[url=", index + 1, StringComparison.Ordinal)))
            {
                allIndexes.Add(index);
            }

            foreach (var start in allIndexes)
            {
                var urlEnd = text.IndexOf("]", start, StringComparison.Ordinal);
                var end = text.IndexOf("[/url]", start, StringComparison.Ordinal);

                if (end == -1)
                {
                    continue;
                }

                var url = text.Substring(start + 5, urlEnd - start - 5);
                var title = text.Substring(urlEnd + 1, end - urlEnd - 1);

                // Substitute [url] by <a>.
                sb.Remove(start, end - start + 6);

                if (IsSafeUrl(url))
                {
                    var encodedUrl = HttpUtility.HtmlEncode(url);
                    var encodedTitle = HttpUtility.HtmlEncode(title);
                    sb.Insert(start, string.Format("<a href=\"{0}\">{1}</a>", encodedUrl, encodedTitle));
                }
                else
                {
                    sb.Insert(start, HttpUtility.HtmlEncode(title));
                }
            }

            // [img]
            index = -1;
            allIndexes.Clear();

            while (-1 != (index = text.IndexOf("[img]", index + 1, StringComparison.Ordinal)))
            {
                allIndexes.Add(index);
            }

            foreach (var start in allIndexes)
            {
                var end = text.IndexOf("[/img]", start, StringComparison.Ordinal);

                if (end == -1)
                {
                    continue;
                }

                var url = text.Substring(start + 5, end - start - 5);

                // Substitue [img] by <img>.
                sb.Remove(start, end - start + 6);

                if (!string.IsNullOrEmpty(url))
                {
                    if (url[0] == '~')
                        url = VirtualPathUtility.ToAbsolute(url);
                }

                if (IsSafeUrl(url))
                {
                    var encodedUrl = HttpUtility.HtmlEncode(url);
                    sb.Insert(start, string.Format("<img src=\"{0}\" />", encodedUrl));
                }
            }

            return sb.ToString();
        }
    }
}