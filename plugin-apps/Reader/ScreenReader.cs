using Android.Graphics;
using Android.Views.Accessibility;

namespace ZBoard.Reader;

/// <summary>Sammelt die sichtbaren Texte eines Fensters. Passwortfelder und Schaltflächen bleiben außen vor.</summary>
static class ScreenReader
{
    const int MaxNodes = 3000;
    const int MaxDepth = 80;

    public static ScreenSnapshot Read(AccessibilityNodeInfo root)
    {
        var texts = new List<ScreenText>();
        string? focused = null, other = null;
        int nodes = 0;
        Visit(root, 0);
        return new ScreenSnapshot(texts, focused ?? other);

        // Ergebnis: Hat dieser Zweig Text geliefert?
        bool Visit(AccessibilityNodeInfo node, int depth)
        {
            if (++nodes > MaxNodes || depth > MaxDepth || !node.VisibleToUser || node.Password) return false;
            if (node.Editable)
            {
                string content = node.ShowingHintText ? string.Empty : node.Text ?? string.Empty;
                if (node.Focused) focused = content;
                else if (content.Length > 0) other ??= content;
                return true;
            }

            string type = node.ClassName ?? string.Empty;
            if (type.EndsWith("Button", StringComparison.Ordinal)) return false;

            string? text = node.Text;
            bool found = !string.IsNullOrWhiteSpace(text);
            if (found) Add(node, text!);

            bool below = false;
            for (int i = 0; i < node.ChildCount; i++)
            {
                if (node.GetChild(i) is { } child) below |= Visit(child, depth + 1);
            }

            // Manche Apps beschreiben die ganze Nachricht nur in der Beschreibung des Behälters
            if (!found && !below && !type.EndsWith("ImageView", StringComparison.Ordinal)
                && !string.IsNullOrWhiteSpace(node.ContentDescription))
            {
                Add(node, node.ContentDescription!);
                found = true;
            }

            return found || below;
        }

        void Add(AccessibilityNodeInfo node, string text)
        {
            using var bounds = new Rect();
            node.GetBoundsInScreen(bounds);
            texts.Add(new ScreenText(text, bounds.Top, bounds.Bottom));
        }
    }
}
