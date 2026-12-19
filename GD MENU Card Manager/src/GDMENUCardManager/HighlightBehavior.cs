using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;

namespace GDMENUCardManager
{
    // Highlights every occurrence of Query inside a TextBlock. Set SourceText
    // instead of Text. The text renders as inline runs with the matched
    // segments given a contrasting background.
    public static class HighlightBehavior
    {
        public static readonly DependencyProperty SourceTextProperty = DependencyProperty.RegisterAttached(
            "SourceText", typeof(string), typeof(HighlightBehavior), new PropertyMetadata(null, OnChanged));

        public static readonly DependencyProperty QueryProperty = DependencyProperty.RegisterAttached(
            "Query", typeof(string), typeof(HighlightBehavior), new PropertyMetadata(null, OnChanged));

        public static void SetSourceText(DependencyObject obj, string value) => obj.SetValue(SourceTextProperty, value);
        public static string GetSourceText(DependencyObject obj) => (string)obj.GetValue(SourceTextProperty);
        public static void SetQuery(DependencyObject obj, string value) => obj.SetValue(QueryProperty, value);
        public static string GetQuery(DependencyObject obj) => (string)obj.GetValue(QueryProperty);

        private static void OnChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (!(d is TextBlock tb)) return;

            var text = GetSourceText(tb) ?? string.Empty;
            var query = GetQuery(tb)?.Trim();

            tb.Inlines.Clear();
            if (string.IsNullOrEmpty(query))
            {
                tb.Inlines.Add(new Run(text));
                return;
            }

            int pos = 0;
            while (pos < text.Length)
            {
                int hit = text.IndexOf(query, pos, StringComparison.InvariantCultureIgnoreCase);
                if (hit < 0)
                {
                    tb.Inlines.Add(new Run(text.Substring(pos)));
                    break;
                }
                if (hit > pos)
                    tb.Inlines.Add(new Run(text.Substring(pos, hit - pos)));
                var match = new Run(text.Substring(hit, query.Length));
                match.SetResourceReference(TextElement.BackgroundProperty, "Theme.Mark");
                match.SetResourceReference(TextElement.ForegroundProperty, "Theme.OnMark");
                tb.Inlines.Add(match);
                pos = hit + query.Length;
            }
        }
    }
}
