using System;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace Skerry;

// Spinning disc and bouncing bars. They run only while music plays and the island shows.
public partial class IslandWindow
{
    private bool _playing, _moving;

    private void UpdateMotion()
    {
        bool move = _playing && _hasMedia && IsVisible;
        if (move == _moving) return;
        _moving = move;

        if (move)
            Spin.BeginAnimation(RotateTransform.AngleProperty, Loop(Spin.Angle, Spin.Angle + 360, 4, false));
        else
        {
            double angle = Spin.Angle % 360;   // pause where it is
            Spin.BeginAnimation(RotateTransform.AngleProperty, null);
            Spin.Angle = angle;
        }

        double seconds = 0.32;
        foreach (System.Windows.Shapes.Rectangle bar in Bars.Children)
        {
            var scale = (ScaleTransform)bar.RenderTransform;
            if (scale.IsFrozen) bar.RenderTransform = scale = scale.Clone();
            scale.BeginAnimation(ScaleTransform.ScaleYProperty, move ? Loop(0.3, 1, seconds, true) : null);
            seconds += 0.11;   // different speeds look like a sound wave
        }
    }

    private static DoubleAnimation Loop(double from, double to, double seconds, bool backAndForth)
    {
        var a = new DoubleAnimation(from, to, TimeSpan.FromSeconds(seconds))
        {
            RepeatBehavior = RepeatBehavior.Forever,
            AutoReverse = backAndForth
        };
        Timeline.SetDesiredFrameRate(a, 24);   // keeps CPU use low
        return a;
    }
}
