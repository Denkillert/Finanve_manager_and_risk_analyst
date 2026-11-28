using System.Text;
using System.Text.RegularExpressions;
using FinanveManager.Data.Localization;

namespace FinanveManager.Web.Services;

/// <summary>
/// Переводит готовый HTML-ответ на белорусский язык: текстовые узлы, подписи полей,
/// подсказки и строковые литералы в сценариях. Разметка, стили и значения полей не меняются.
/// Содержимое <c>textarea</c>, <c>pre</c>, <c>code</c> и <c>style</c> остаётся нетронутым.
/// </summary>
public static class HtmlLocalizer
{
    private const char PlaceholderStart = '\u0001';
    private const char PlaceholderEnd = '\u0002';

    private static readonly Regex TextNode = new(@">([^<>]+)<", RegexOptions.Compiled);
    private static readonly Regex Attribute = new(
        @"(?<name>\bplaceholder|\btitle|\baria-label|\balt)=""(?<value>[^""]*)""",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);
    private static readonly Regex ScriptBlock = new(
        @"(<script\b[^>]*>)(.*?)(</script\s*>)",
        RegexOptions.Compiled | RegexOptions.Singleline | RegexOptions.IgnoreCase);
    // Защищаем только содержимое блока: атрибуты открывающего тега (placeholder, title)
    // должны переводиться как обычные подписи.
    private static readonly Regex ProtectedBlock = new(
        @"(?<open><(?<tag>textarea|pre|code|style)\b[^>]*>)(?<body>.*?)(?<close></\k<tag>\s*>)",
        RegexOptions.Compiled | RegexOptions.Singleline | RegexOptions.IgnoreCase);
    private static readonly Regex HtmlLang = new(
        @"<html\b([^>]*?)\blang=""[^""]*""",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);
    private static readonly Regex InputValue = new(
        @"<input\b[^>]*?\btype=""(?:submit|button|reset)""[^>]*?\bvalue=""(?<value>[^""]*)""",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);
    private static readonly Regex Whitespace = new(@"\s+", RegexOptions.Compiled);
    private static readonly Regex Placeholder = new(
        "\u0001(\\d+)\u0002", RegexOptions.Compiled);

    private static readonly Regex Cyrillic = new("[А-Яа-яЁё]", RegexOptions.Compiled);

    public static string Translate(string html)
    {
        if (!Loc.IsBy || string.IsNullOrEmpty(html))
        {
            return html;
        }

        // Служебные блоки (формы ввода, код, стили) не переводим и не переформатируем.
        var protectedBlocks = new List<string>();
        html = ProtectedBlock.Replace(html, match =>
        {
            protectedBlocks.Add(match.Groups["body"].Value);
            return match.Groups["open"].Value
                + $"{PlaceholderStart}{protectedBlocks.Count - 1}{PlaceholderEnd}"
                + match.Groups["close"].Value;
        });

        // В сценариях переводим строковые литералы, не трогая разметку.
        html = ScriptBlock.Replace(html, match =>
            match.Groups[1].Value + Loc.TranslateText(match.Groups[2].Value) + match.Groups[3].Value);

        html = HtmlLang.Replace(html, "<html$1lang=\"be\"");

        html = TextNode.Replace(html, match =>
        {
            var text = match.Groups[1].Value;
            if (!Cyrillic.IsMatch(text))
            {
                return match.Value;
            }

            // В HTML переносы и отступы внутри текста незначащи: сводим их к одному пробелу,
            // чтобы переводились фразы, разбитые по строкам в исходной разметке.
            var normalized = Whitespace.Replace(text, " ");
            return ">" + Loc.TranslateText(normalized) + "<";
        });

        html = Attribute.Replace(html, match =>
        {
            var value = match.Groups["value"].Value;
            if (!Cyrillic.IsMatch(value))
            {
                return match.Value;
            }

            return $"{match.Groups["name"].Value}=\"{Loc.TranslateText(value)}\"";
        });

        html = InputValue.Replace(html, match =>
        {
            var value = match.Groups["value"].Value;
            return Cyrillic.IsMatch(value)
                ? match.Value.Replace($"value=\"{value}\"", $"value=\"{Loc.TranslateText(value)}\"")
                : match.Value;
        });

        html = Placeholder.Replace(html, match =>
            int.TryParse(match.Groups[1].Value, out var index) && index < protectedBlocks.Count
                ? protectedBlocks[index]
                : string.Empty);

        return html;
    }

    public static Encoding ResponseEncoding(string? contentType)
    {
        if (contentType is not null)
        {
            var marker = contentType.IndexOf("charset=", StringComparison.OrdinalIgnoreCase);
            if (marker >= 0)
            {
                var charset = contentType[(marker + 8)..].Trim().Trim('"', ';', ' ');
                try
                {
                    return Encoding.GetEncoding(charset);
                }
                catch (ArgumentException)
                {
                    // Неизвестная кодировка — используем UTF-8.
                }
            }
        }

        return Encoding.UTF8;
    }
}
