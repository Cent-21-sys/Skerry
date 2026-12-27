using System;

namespace Skerry.Core;

// A tiny physics spring. Higher stiffness = faster, lower damping = bouncier.
public sealed class Spring
{
    private const double Stiffness = 320, Damping = 26;
    private double _velocity;
    public double Value { get; private set; }
    public double Target { get; set; }
    public bool Settled => Value == Target && _velocity == 0;

    public Spring(double start) => Value = Target = start;

    public void Step(double dt)
    {
        for (int i = 0; i < 4; i++)
        {
            _velocity += (Stiffness * (Target - Value) - Damping * _velocity) * dt / 4;
            Value += _velocity * dt / 4;
        }
        if (Math.Abs(Target - Value) < 0.3 && Math.Abs(_velocity) < 3)
        {
            Value = Target;
            _velocity = 0;
        }
    }
}
