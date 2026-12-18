using Godot;
using System;

[GlobalClass]
public partial class FurnitureData : Resource
{
    [Export] public string Name { get; set; } = "";
    [Export] public float ThrowRotationSpeed { get; set; }
    [Export] public float ThrowMovementSpeed { get; set; }
    [Export] public PackedScene GlbMesh { get; set; }
    [Export] public PackedScene GlbFragmentsMesh { get; set; }
}
