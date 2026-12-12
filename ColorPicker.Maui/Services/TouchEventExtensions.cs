using System.Collections;

namespace ColorPicker.Maui.Services;

/// <summary>
/// Provides helpers for extracting touch points from MAUI touch events.
/// </summary>
internal static class TouchEventExtensions
{
    /// <summary>
    /// Extracts the first touch point from a MAUI touch event when one is available.
    /// </summary>
    public static bool TryGetFirstTouch(this TouchEventArgs eventArgs, out PointF point)
    {
        ArgumentNullException.ThrowIfNull(eventArgs);

        IEnumerator touches = eventArgs.Touches.GetEnumerator();

        try
        {
            if (touches.MoveNext())
            {
                point = (PointF)touches.Current!;

                return true;
            }
        }
        finally
        {
            (touches as IDisposable)?.Dispose();
        }

        point = default;

        return false;
    }
}
