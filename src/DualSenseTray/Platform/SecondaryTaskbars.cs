using System.Runtime.InteropServices;
using System.Windows.Automation;
using DualSenseTray.Core.Platform;

namespace DualSenseTray.Platform;

/// <summary>A second-screen taskbar and what's on it, in physical pixels.</summary>
public sealed record SecondaryTaskbar(RectD Bounds, RectD? Clock, IReadOnlyList<RectD> AppButtons);

/// <summary>
/// Finds the taskbars Windows shows on other screens. They have no tray area, so the app places its own icon on them;
/// UI Automation reports where their clock and app buttons are.
/// </summary>
public static class SecondaryTaskbars
{
    private const string TaskbarClass = "Shell_SecondaryTrayWnd";
    private const string ClockClass = "SystemTray.OmniButton";
    private const string AppButtonClass = "Taskbar.TaskListButtonAutomationPeer";

    /// <summary>Every second taskbar; empty if there are none or Explorer is busy (e.g. restarting).</summary>
    public static IReadOnlyList<SecondaryTaskbar> Find()
    {
        try
        {
            var found = new List<SecondaryTaskbar>();
            // Fetch class name and bounds along with each element (one cross-process round trip, not three).
            var cache = new CacheRequest();
            cache.Add(AutomationElement.ClassNameProperty);
            cache.Add(AutomationElement.BoundingRectangleProperty);
            using var active = cache.Activate();
            var bars = AutomationElement.RootElement.FindAll(TreeScope.Children,
                new PropertyCondition(AutomationElement.ClassNameProperty, TaskbarClass));
            foreach (AutomationElement bar in bars)
            {
                RectD? clock = null;
                var buttons = new List<RectD>();
                var parts = bar.FindAll(TreeScope.Descendants, new OrCondition(
                    new PropertyCondition(AutomationElement.ClassNameProperty, ClockClass),
                    new PropertyCondition(AutomationElement.ClassNameProperty, AppButtonClass)));
                foreach (AutomationElement part in parts)
                {
                    var r = ToRect(part.Cached.BoundingRectangle);
                    if (r.Width <= 0) continue;
                    if (part.Cached.ClassName == ClockClass) clock = r;
                    else buttons.Add(r);
                }
                found.Add(new SecondaryTaskbar(ToRect(bar.Cached.BoundingRectangle), clock, buttons));
            }
            return found;
        }
        catch (Exception e) when (e is ElementNotAvailableException or COMException or InvalidOperationException or TimeoutException)
        {
            return Array.Empty<SecondaryTaskbar>();
        }
    }

    private static RectD ToRect(System.Windows.Rect r) => r.IsEmpty ? default : new RectD(r.X, r.Y, r.Width, r.Height);
}
