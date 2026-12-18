using Godot;
using System;

[GlobalClass]
public partial class BloodSpurt : Node3D
{
    public bool IsSparksShown { get; set; } = true;
    public override void _Ready()
    {
        var blood = GetNode<GpuParticles3D>("%Blood");
        if (IsSparksShown) GetNode<GpuParticles3D>("%Sparks").Emitting = true;
        blood.Emitting = true;
        blood.Finished += QueueFree;
    }
}
