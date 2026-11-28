using System.Reflection;
using System.Text;

namespace FinanveManager.Data.Localization;

/// <summary>Язык интерфейса приложения.</summary>
public enum AppLanguage
{
    Ru = 0,
    By = 1
}

/// <summary>
/// Единая точка локализации интерфейса для Web- и WPF-клиентов.
/// Переводы хранятся в embedded-ресурсе <c>belarusian.tsv</c> в формате «русская строка \t белорусская строка».
/// Поиск по тексту выполняется по самому длинному совпадению (trie), поэтому корректно
/// переводятся и целые подписи, и фрагменты вида «Разделов: 5 из 5».
/// </summary>
public static class Loc
{
    private static readonly AsyncLocal<AppLanguage?> CurrentLanguage = new();
    private static AppLanguage _defaultLanguage;

    /// <summary>
    /// Язык по умолчанию для процесса. Используется WPF-клиентом: значение AsyncLocal
    /// не переживает переключение контекста диспетчера, а настройка нужна всему приложению.
    /// Web-клиент задаёт <see cref="Current"/> на каждый запрос и это значение имеет приоритет.
    /// </summary>
    public static AppLanguage Default
    {
        get => _defaultLanguage;
        set => _defaultLanguage = value;
    }

    public static AppLanguage Current
    {
        get => CurrentLanguage.Value ?? _defaultLanguage;
        set => CurrentLanguage.Value = value;
    }

    public static bool IsBy => Current == AppLanguage.By;

    public static string Code => IsBy ? "be" : "ru";

    /// <summary>Название языка для переключателя (на самом языке).</summary>
    public static string DisplayName(AppLanguage language) =>
        language == AppLanguage.By ? "Беларуская" : "Русский";

    public static AppLanguage Parse(string? code) =>
        string.Equals(code, "be", StringComparison.OrdinalIgnoreCase) ||
        string.Equals(code, "by", StringComparison.OrdinalIgnoreCase) ||
        string.Equals(code, "be-BY", StringComparison.OrdinalIgnoreCase)
            ? AppLanguage.By
            : AppLanguage.Ru;

    private static bool IsWordChar(char c) => char.IsLetter(c);

    public static IReadOnlyDictionary<string, string> Translations => Map;

    private static readonly Dictionary<string, string> Map = Load();
    private static readonly TrieNode Root = BuildTrie(Map);

    /// <summary>Переводит точную строку (для подписей, заголовков, сообщений).</summary>
    public static string T(string? ru)
    {
        if (string.IsNullOrEmpty(ru) || !IsBy)
        {
            return ru ?? string.Empty;
        }

        return Map.TryGetValue(ru, out var by) ? by : ru;
    }

    /// <summary>Переводит произвольный текст: сначала точное совпадение, затем самое длинное вхождение.</summary>
    public static string TranslateText(string? text)
    {
        if (string.IsNullOrEmpty(text) || !IsBy)
        {
            return text ?? string.Empty;
        }

        var trimmed = text.Trim();
        if (trimmed.Length > 0 && Map.TryGetValue(trimmed, out var exact))
        {
            var start = text.IndexOf(trimmed, StringComparison.Ordinal);
            return string.Concat(text.AsSpan(0, start), exact, text.AsSpan(start + trimmed.Length));
        }

        return TranslateByLongestMatch(text);
    }

    public static bool TryGet(string? ru, out string by)
    {
        if (!string.IsNullOrEmpty(ru) && Map.TryGetValue(ru, out var value))
        {
            by = value;
            return true;
        }

        by = ru ?? string.Empty;
        return false;
    }

    private static string TranslateByLongestMatch(string text)
    {
        var sb = new StringBuilder(text.Length + 16);
        var i = 0;
        while (i < text.Length)
        {
            var node = Root;
            var bestLength = 0;
            string? bestValue = null;
            var leftBoundary = i == 0 || !IsWordChar(text[i - 1]);

            for (var j = i; j < text.Length; j++)
            {
                if (!node.Next.TryGetValue(text[j], out var next))
                {
                    break;
                }

                node = next;
                if (node.Value is not null && leftBoundary)
                {
                    var end = j + 1;
                    if (end == text.Length || !IsWordChar(text[end]))
                    {
                        bestLength = end - i;
                        bestValue = node.Value;
                    }
                }
            }

            if (bestValue is not null)
            {
                sb.Append(bestValue);
                i += bestLength;
            }
            else
            {
                sb.Append(text[i]);
                i++;
            }
        }

        return sb.ToString();
    }

    private static Dictionary<string, string> Load()
    {
        var map = new Dictionary<string, string>(StringComparer.Ordinal);
        var assembly = typeof(Loc).GetTypeInfo().Assembly;
        var resource = assembly.GetManifestResourceNames()
            .FirstOrDefault(n => n.EndsWith("belarusian.tsv", StringComparison.OrdinalIgnoreCase));
        if (resource is null)
        {
            return map;
        }

        using var stream = assembly.GetManifestResourceStream(resource);
        if (stream is null)
        {
            return map;
        }

        using var reader = new StreamReader(stream, Encoding.UTF8, true);
        string? line;
        while ((line = reader.ReadLine()) is not null)
        {
            if (line.Length == 0 || line.StartsWith('#'))
            {
                continue;
            }

            var tab = line.IndexOf('\t');
            if (tab <= 0)
            {
                continue;
            }

            var ru = line[..tab].TrimEnd();
            var by = line[(tab + 1)..].TrimEnd();
            if (ru.Length > 0 && by.Length > 0)
            {
                map[ru] = by;
            }
        }

        return map;
    }

    private static TrieNode BuildTrie(Dictionary<string, string> map)
    {
        var root = new TrieNode();
        foreach (var pair in map)
        {
            var node = root;
            foreach (var ch in pair.Key)
            {
                if (!node.Next.TryGetValue(ch, out var next))
                {
                    next = new TrieNode();
                    node.Next[ch] = next;
                }

                node = next;
            }

            node.Value = pair.Value;
        }

        return root;
    }

    private sealed class TrieNode
    {
        public Dictionary<char, TrieNode> Next { get; } = new();
        public string? Value { get; set; }
    }
}
