using Godot;
using System;

[GlobalClass]
public partial class EnemyStateData : RefCounted
{
    public int Damage { get; private set; }
    public Vector3 ImpactDirection { get; private set; }
    public Vector3 Impulse { get; private set; }
    public float KnockbackForce { get; private set; }
    public ThrownItem ThrownItem { get; private set; }
    public Basis ThrownItemBasis { get; private set; }
    public EnemyStateData SetDamage(int value) { Damage = value; return this; }
    public EnemyStateData SetImpactDirection(Vector3 value) { ImpactDirection = value; return this; }
    public EnemyStateData SetImpulse(Vector3 value) { Impulse = value; return this; }
    public EnemyStateData SetKnockbackForce(float value) { KnockbackForce = value; return this; }
    public EnemyStateData SetThrownItem(ThrownItem value) { ThrownItem = value; return this; }
    public EnemyStateData SetThrownItemBasis(Basis value) { ThrownItemBasis = value; return this; }
}
