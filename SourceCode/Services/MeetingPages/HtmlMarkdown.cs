using System.Net;
using System.Text;
using System.Text.RegularExpressions;

namespace ModulesRegistry.Services.MeetingPages;

/// <summary>
/// Converts the HTML of a part of a page to Markdown: headings, paragraphs, line breaks, lists, tables, bold and italic text, and web
/// links are kept; images, scripts, styles and all other markup are removed. No HTML is left: the characters &lt; and &gt; in the text
/// become ‹ and ›.
/// </summary>
public static partial class HtmlMarkdown
{
    private const char LineBreak = '\v';

    public static string Convert(string html)
    {
        var writer = new MarkdownWriter();
        foreach (Match token in TokenPattern().Matches(WithoutElements(html, HiddenElementPattern())))
        {
            var name = token.Groups["name"].Value.ToLowerInvariant();
            if (name.Length == 0) writer.Text(token.Value);
            else if (token.Groups["end"].Length > 0) writer.EndTag(name);
            else writer.StartTag(name, token.Groups["attributes"].Value);
        }
        return writer.ToString();
    }

    /// <summary>The text of the HTML on one line, without markup.</summary>
    public static string PlainText(string html) =>
        WhiteSpacePattern().Replace(WebUtility.HtmlDecode(TagPattern().Replace(html, " ")), " ").Trim();

    /// <summary>The content of the element whose start tag begins at <paramref name="start"/>; to the end when its end tag is missing.</summary>
    public static string ElementContent(string html, int start)
    {
        var contentStart = html.IndexOf('>', start) + 1;
        var (contentEnd, _) = End(html, start);
        return contentStart == 0 ? string.Empty : html[contentStart..Math.Max(contentStart, contentEnd)];
    }

    /// <summary>The HTML without the elements whose start tags match <paramref name="startTag"/>, their content included.</summary>
    public static string WithoutElements(string html, Regex startTag)
    {
        var result = new StringBuilder(html.Length);
        var position = 0;
        while (startTag.Match(html, position) is { Success: true } match)
        {
            result.Append(html, position, match.Index - position);
            (_, position) = End(html, match.Index);
        }
        return result.Append(html, position, html.Length - position).ToString();
    }

    // Where the element's content ends and where its end tag ends, counting nested elements of the same name.
    private static (int Content, int Element) End(string html, int start)
    {
        var name = TokenPattern().Match(html, start).Groups["name"].Value;
        var depth = 0;
        foreach (var token in TokenPattern().Matches(html, start).Where(t => t.Groups["name"].Value.EqualsCaseInsensitive(name)))
        {
            depth += token.Groups["end"].Length > 0 ? -1 : 1;
            if (depth == 0) return (token.Index, token.Index + token.Length);
        }
        return (html.Length, html.Length);
    }

    [GeneratedRegex("""<!--.*?-->|<(?<end>/?)(?<name>[a-zA-Z][a-zA-Z0-9]*)(?<attributes>(?:"[^"]*"|'[^']*'|[^'">])*)>|[^<]+|<""", RegexOptions.Singleline)]
    private static partial Regex TokenPattern();

    [GeneratedRegex("<(?:script|style|button|form|select|textarea|noscript)[ >]", RegexOptions.IgnoreCase)]
    private static partial Regex HiddenElementPattern();

    [GeneratedRegex("<[^>]*>")]
    private static partial Regex TagPattern();

    [GeneratedRegex(@"\s+")]
    private static partial Regex WhiteSpacePattern();

    [GeneratedRegex("""(?:^|\s)href\s*=\s*(?:"([^"]*)"|'([^']*)')""", RegexOptions.IgnoreCase)]
    private static partial Regex HrefPattern();

    private sealed class MarkdownWriter
    {
        private readonly StringBuilder _text = new();
        // The elements whose Markdown is written when they end, with where their text starts.
        private readonly Stack<(string Name, int Start, string? Address)> _open = new();
        private readonly Stack<bool> _lists = new();
        private int _rows;
        private int _cells;

        private bool IsAtLineStart => _text.Length == 0 || _text[^1] is '\n' or LineBreak;

        public void Text(string html)
        {
            if (html.StartsWith("<!--", StringComparison.Ordinal)) return;
            var text = WhiteSpacePattern().Replace(WebUtility.HtmlDecode(html), " ").Replace('<', '‹').Replace('>', '›');
            if (IsAtLineStart || _text[^1] == ' ') text = text.TrimStart();
            _text.Append(text);
        }

        public void StartTag(string name, string attributes)
        {
            switch (name)
            {
                case "br": _text.Append(LineBreak); break;
                case "p" or "div" or "dl" or "blockquote": Block(); break;
                case "ul" or "ol":
                    _lists.Push(name == "ol");
                    if (_lists.Count == 1) Block();
                    break;
                case "li":
                    Line();
                    _text.Append(' ', 2 * Math.Max(0, _lists.Count - 1)).Append(_lists.TryPeek(out var isNumbered) && isNumbered ? "1. " : "- ");
                    break;
                case "table": Block(); _rows = 0; break;
                case "tr": Line(); _cells = 0; break;
                case "td" or "th" or "strong" or "b" or "em" or "i": Open(); break;
                case "h1" or "h2" or "h3" or "h4" or "h5" or "h6": Block(); Open(); break;
                case "a":
                    var href = HrefPattern().Match(attributes);
                    Open(WebUtility.HtmlDecode($"{href.Groups[1].Value}{href.Groups[2].Value}"));
                    break;
            }

            void Open(string? address = null) => _open.Push((name, _text.Length, address));
        }

        public void EndTag(string name)
        {
            switch (name)
            {
                case "p" or "div" or "dl" or "blockquote" or "table": Block(); break;
                case "ul" or "ol":
                    _lists.TryPop(out _);
                    if (_lists.Count == 0) Block();
                    break;
                case "tr" when _cells > 0:
                    _text.Append('|');
                    if (_rows++ == 0) _text.Append('\n').Insert(_text.Length, "|---", _cells).Append('|');
                    Line();
                    break;
                case "td" or "th":
                    if (Close() is { } cell)
                    {
                        _text.Append($"| {OneLine(cell.Content).Replace('|', '/')} ");
                        _cells++;
                    }
                    break;
                case "strong" or "b": Emphasis("**"); break;
                case "em" or "i": Emphasis("*"); break;
                case "h1" or "h2" or "h3" or "h4" or "h5" or "h6":
                    if (Close() is { } heading && OneLine(heading.Content).Replace("**", string.Empty) is { Length: > 0 } title)
                    {
                        _text.Append('#', name[1] - '0').Append(' ').Append(title);
                    }
                    Block();
                    break;
                case "a": Link(); break;
            }

            // The element's text, taken out of what is written; null when it wasn't opened.
            (string Content, string? Address)? Close()
            {
                if (!_open.Any(o => o.Name == name)) return null;
                while (_open.TryPop(out var open))
                {
                    if (open.Name != name) continue;
                    var start = Math.Min(open.Start, _text.Length);
                    var content = _text.ToString(start, _text.Length - start);
                    _text.Length = start;
                    return (content, open.Address);
                }
                return null;
            }

            // Spaces belong outside the marks, and text over several lines can't be marked.
            void Emphasis(string mark)
            {
                if (Close() is not { } element) return;
                var content = element.Content.Trim(' ', LineBreak, '\n');
                _text.Append(content.Length == 0 || content.AsSpan().IndexOfAny('\n', LineBreak, '*') >= 0 ?
                    element.Content :
                    element.Content.Replace(content, $"{mark}{content}{mark}"));
            }

            void Link()
            {
                if (Close() is not { } element) return;
                var content = element.Content.Trim();
                var isWebAddress = Uri.TryCreate(element.Address, UriKind.Absolute, out var address) && (address.Scheme == Uri.UriSchemeHttp || address.Scheme == Uri.UriSchemeHttps);
                if (!isWebAddress || content.Length == 0 || content.Contains('\n')) _text.Append(element.Content);
                // A text that is an address, possibly shortened, says nothing more than the address.
                else if (content.StartsWith("http", StringComparison.OrdinalIgnoreCase) || content.StartsWith("www.", StringComparison.OrdinalIgnoreCase)) _text.Append(element.Address);
                else _text.Append($"[{OneLine(content)}]({element.Address})");
            }
        }

        public override string ToString()
        {
            var result = new StringBuilder(_text.Length);
            var lines = _text.ToString().Split('\n').SelectMany(Lines).ToList();
            var blank = true;
            for (var i = 0; i < lines.Count; i++)
            {
                var (line, isBroken) = lines[i];
                if (line.Length == 0)
                {
                    if (!blank) result.Append('\n');
                    blank = true;
                    continue;
                }
                // Two spaces are Markdown's line break within a paragraph.
                result.Append(line).Append(isBroken && i + 1 < lines.Count && lines[i + 1].Text.Length > 0 ? "  \n" : "\n");
                blank = false;
            }
            return result.ToString().Trim();

            static IEnumerable<(string Text, bool IsBroken)> Lines(string line)
            {
                var parts = line.Split(LineBreak);
                return parts.Select((part, index) => (part.TrimEnd(), index < parts.Length - 1));
            }
        }

        private void Line()
        {
            if (_text.Length > 0 && _text[^1] != '\n') _text.Append('\n');
        }

        private void Block()
        {
            Line();
            if (_text.Length > 1 && _text[^2] != '\n') _text.Append('\n');
        }

        private static string OneLine(string text) => WhiteSpacePattern().Replace(text, " ").Trim();
    }
}