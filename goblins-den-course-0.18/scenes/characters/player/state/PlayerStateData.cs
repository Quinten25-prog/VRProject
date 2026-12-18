using Godot;
using System;

[GlobalClass]
public partial class PlayerStateData : RefCounted
{
    public int Damage { get; private set; }
    public Vector3 ImpactDirection { get; private set; }
    public PlayerStateData SetDamage(int value) { Damage = value; return this; }
    public PlayerStateData SetImpactDirection(Vector3 value) { ImpactDirection = value; return this; }
}
