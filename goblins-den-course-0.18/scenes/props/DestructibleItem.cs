using Godot;
using System;

[GlobalClass]
public partial class DestructibleItem : Node3D
{
    [Export] public FurnitureData FurnitureData { get; set; }
    private Node3D _destructibleObject;
    public override void _Ready()
    {
        if (FurnitureData == null) return;
        _destructibleObject = FurnitureData.GlbFragmentsMesh.Instantiate<Node3D>();
        AddChild(_destructibleObject);
        foreach (RigidBody3D fragment in _destructibleObject.GetChildren()) fragment.SetCollisionLayerValue(1, false);
    }
    public void Explode()
    {
        if (_destructibleObject == null) return;
        AudioManager.Instance.Play("barrel-destroy", GetNode<AudioStreamPlayer3D>("%AudioStreamPlayer3D"));
        foreach (RigidBody3D fragment in _destructibleObject.GetChildren()) fragment.ApplyImpulse(fragment.Position * 5, GlobalPosition);
        GameEvents.Instance.EmitSignal(GameEvents.SignalName.ImpactFelt, (int)GameEvents.ImpactIntensity.Medium);
    }
}
