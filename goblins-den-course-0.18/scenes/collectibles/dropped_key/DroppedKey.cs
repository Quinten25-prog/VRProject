using Godot;
using System;

[GlobalClass]
public partial class DroppedKey : RigidBody3D
{
    [Export] public Door.KeyColor Color { get; set; }
    [Export] public MeshInstance3D Mesh { get; set; }
    public override void _Ready()
    {
        var material = (StandardMaterial3D)Mesh.GetActiveMaterial(0).Duplicate();
        material.AlbedoColor = Door.ColorMap[Color];
        material.EmissionEnabled = true;
        material.Emission = Door.ColorMap[Color];
        material.EmissionEnergyMultiplier = 3;
        Mesh.SetSurfaceOverrideMaterial(0, material);
        GetNode<OmniLight3D>("%OmniLight3D").LightColor = Door.ColorMap[Color];
        AngularVelocity = Vector3.Up * 10;
        GetNode<Area3D>("%PlayerDetectionArea").BodyEntered += OnPlayerEntered;
    }
    private void OnPlayerEntered(Node3D body)
    {
        if (body is not Player) return;
        GameState.Instance.ObtainKey(Color);
        QueueFree();
    }
}
