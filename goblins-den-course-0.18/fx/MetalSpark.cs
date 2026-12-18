using Godot;
using System;

[GlobalClass]
public partial class MetalSpark : GpuParticles3D
{
    public override void _Ready() { Emitting = true; Finished += QueueFree; }
}
