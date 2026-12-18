using Godot;
using System;

[GlobalClass]
public partial class EquipedItem : Node3D
{
    [Export] public bool IsAlwaysInFront { get; set; }
    [Export] public FurnitureData FurnitureData { get; set; }
    [Export] public ShieldData ShieldData { get; set; }
    [Export] public WeaponData WeaponData { get; set; }
    public override void _Ready()
    {
        var prefab = WeaponData?.GlbMesh ?? ShieldData?.GlbMesh ?? FurnitureData?.GlbMesh;
        if (prefab == null) return;
        var item = prefab.Instantiate();
        AddChild(item);
        if (item.GetChild(0) is MeshInstance3D mesh && IsAlwaysInFront)
            mesh.MaterialOverride = (Material)GD.Load<Material>("res://materials/zclip_material.tres").Duplicate();
    }
}
