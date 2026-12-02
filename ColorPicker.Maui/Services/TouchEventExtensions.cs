using System.Collections;

namespace ColorPicker.Maui.Services;

internal static class TouchEventExtensions
{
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
