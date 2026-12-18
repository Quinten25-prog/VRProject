using Godot;
using System;

[GlobalClass]
public partial class WeaponData : Resource
{
    [Export] public string Name { get; set; } = "";
    [Export] public int Condition { get; set; }
    [Export] public int MaxCondition { get; set; }
    [Export] public int DamageMin { get; set; }
    [Export] public int DamageMax { get; set; }
    [Export] public Vector3 ImpaleLocalTranslation { get; set; }
    [Export] public float ImpaleLocalRotation { get; set; }
    [Export] public float Reach { get; set; }
    [Export] public float ThrowRotationSpeed { get; set; }
    [Export] public float ThrowMovementSpeed { get; set; }
    [Export] public PackedScene GlbMesh { get; set; }
    public int GetDamageDealt() => GD.RandRange(DamageMin, DamageMax);
    public void DecreaseCondition(int amount) => Condition = Math.Clamp(Condition - amount, 0, MaxCondition);
}
