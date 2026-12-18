using Godot;
using System;

[GlobalClass]
public partial class ShieldData : Resource
{
    [Export] public string Name { get; set; } = "";
    [Export] public int Condition { get; set; }
    [Export] public int MaxCondition { get; set; }
    [Export] public PackedScene GlbMesh { get; set; }
    public void DecreaseCondition(int amount) => Condition = Math.Clamp(Condition - amount, 0, MaxCondition);
}
