using System.Windows.Automation;

namespace ScrollSnap.Core;

public static class ScrollTargets
{
    public static IReadOnlyList<System.Windows.Rect> Find(nint window)
    {
        if (window == 0) return [];
        try
        {
            var root = AutomationElement.FromHandle(window);
            var condition = new PropertyCondition(AutomationElement.IsScrollPatternAvailableProperty, true);
            var elements = root.FindAll(TreeScope.Descendants, condition);
            var targets = new List<System.Windows.Rect>();
            for (int i = 0; i < Math.Min(elements.Count, 256); i++)
            {
                try
                {
                    var element = elements[i];
                    if (!element.TryGetCurrentPattern(ScrollPattern.Pattern, out var pattern) || pattern is not ScrollPattern scroll || !scroll.Current.VerticallyScrollable)
                        continue;
                    var bounds = element.Current.BoundingRectangle;
                    if (bounds.IsEmpty || double.IsNaN(bounds.X) || double.IsNaN(bounds.Y) || double.IsNaN(bounds.Width) || double.IsNaN(bounds.Height) || double.IsInfinity(bounds.X) || double.IsInfinity(bounds.Y) || double.IsInfinity(bounds.Width) || double.IsInfinity(bounds.Height) || bounds.Width < 100 || bounds.Height < 100)
                        continue;
                    targets.Add(bounds);
                }
                catch (Exception) { }
            }
            return targets.OrderBy(r => r.Width * r.Height).ToArray();
        }
        catch (Exception) { return []; }
    }
}