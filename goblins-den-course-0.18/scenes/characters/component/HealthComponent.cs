using Godot;
using System;

[GlobalClass]
public partial class HealthComponent : Node
{
    [Export] public int MaxLife { get; set; }
    [Export] public int CurrentLife { get; set; }
    public void TakeDamage(int damage) => CurrentLife = Math.Clamp(CurrentLife - damage, 0, MaxLife);
    public bool IsDead() => CurrentLife == 0;
}
