using Godot;
using System;

[GlobalClass]
public partial class PickableItem : StaticBody3D
{
    [Export] public MeshInstance3D MeshNode { get; set; }
    [Export] public FurnitureData FurnitureData { get; set; }
    [Export] public ShieldData ShieldData { get; set; }
    [Export] public WeaponData WeaponData { get; set; }
    private Material _highlightMaterial;
    public override void _Ready()
    {
        _highlightMaterial = (Material)GD.Load<Material>("res://materials/highlight_material.tres").Duplicate();
        var prefab = WeaponData?.GlbMesh ?? ShieldData?.GlbMesh;
        if (prefab != null)
        {
            var item = prefab.Instantiate();
            AddChild(item);
            MeshNode = item.GetChild<MeshInstance3D>(0);
        }
        if (MeshNode == null) return;
        GetNode<CollisionShape3D>("%CollisionShape").Shape = MeshNode.Mesh.CreateConvexShape();
        if (WeaponData != null || ShieldData != null)
        {
            GetNode<OmniLight3D>("%PresenceLight").Visible = false;
            MeshNode.MaterialOverride = (Material)GD.Load<Material>("res://materials/glow_material.tres").Duplicate();
        }
    }
    public void Highlight() { if (FurnitureData != null) MeshNode.MaterialOverride = _highlightMaterial; }
    public void Unhighlight() { if (FurnitureData != null) MeshNode.MaterialOverride = null; }
}
