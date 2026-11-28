using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using FinanveManager.Data.Localization;

namespace FinanveManager.WpfClient.Localization;

/// <summary>
/// Переводит подписи в визуальном дереве WPF. Исходная русская строка запоминается
/// в присоединённом свойстве, поэтому переключение языка обратимо и не портит данные.
/// </summary>
public static class WpfLocalizer
{
    private static readonly DependencyProperty OriginalProperty = DependencyProperty.RegisterAttached(
        "Original", typeof(string), typeof(WpfLocalizer), new PropertyMetadata(null));

    private static readonly DependencyProperty RenderedProperty = DependencyProperty.RegisterAttached(
        "Rendered", typeof(string), typeof(WpfLocalizer), new PropertyMetadata(null));

    public static void Apply(DependencyObject? root)
    {
        if (root is null)
        {
            return;
        }

        var visited = new HashSet<DependencyObject>(ReferenceEqualityComparer.Instance);
        Walk(root, visited);
    }

    private static void Walk(DependencyObject node, HashSet<DependencyObject> visited)
    {
        if (!visited.Add(node))
        {
            return;
        }

        TranslateElement(node);

        foreach (var child in LogicalTreeHelper.GetChildren(node))
        {
            if (child is DependencyObject dependencyObject)
            {
                Walk(dependencyObject, visited);
            }
        }

        if (node is Visual or System.Windows.Media.Media3D.Visual3D)
        {
            var count = VisualTreeHelper.GetChildrenCount(node);
            for (var i = 0; i < count; i++)
            {
                Walk(VisualTreeHelper.GetChild(node, i), visited);
            }
        }
    }

    private static void TranslateElement(DependencyObject node)
    {
        if (node is Window window)
        {
            Translate(window, Window.TitleProperty);
        }

        if (node is TextBlock textBlock)
        {
            Translate(textBlock, TextBlock.TextProperty);
        }

        if (node is HeaderedContentControl headered && headered.Header is string)
        {
            Translate(headered, HeaderedContentControl.HeaderProperty);
        }

        if (node is ContentControl contentControl && contentControl.Content is string)
        {
            Translate(contentControl, ContentControl.ContentProperty);
        }

        if (node is FrameworkElement element && element.ToolTip is string)
        {
            Translate(element, FrameworkElement.ToolTipProperty);
        }

        if (node is DataGrid grid)
        {
            foreach (var column in grid.Columns)
            {
                Translate(column, DataGridColumn.HeaderProperty);
            }
        }
    }

    private static void Translate(DependencyObject target, DependencyProperty property)
    {
        if (target.GetValue(property) is not string current || current.Length == 0)
        {
            return;
        }

        var rendered = target.GetValue(RenderedProperty) as string;
        var original = target.GetValue(OriginalProperty) as string;

        // Значение изменилось извне (загрузка данных, команда) — это новая исходная строка.
        if (rendered is null || !string.Equals(current, rendered, StringComparison.Ordinal))
        {
            original = current;
        }

        if (original is null)
        {
            return;
        }

        var targetText = Loc.IsBy ? Loc.TranslateText(original) : original;
        if (!string.Equals(current, targetText, StringComparison.Ordinal))
        {
            // SetCurrentValue не разрушает привязки к модели представления.
            target.SetCurrentValue(property, targetText);
        }

        target.SetValue(OriginalProperty, original);
        target.SetValue(RenderedProperty, targetText);
    }
}
