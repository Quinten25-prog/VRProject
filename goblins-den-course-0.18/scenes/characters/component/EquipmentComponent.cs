using Godot;
using System;

[GlobalClass]
public partial class EquipmentComponent : Node3D
{
    [Export] public FurnitureData FurnitureData { get; set; }
    [Export] public Node3D FurniturePlaceholder { get; set; }
    [Export] public bool IsAlwaysInFront { get; set; }
    [Export] public bool IsLinkedToUi { get; set; }
    [Export] public ShieldData ShieldData { get; set; }
    [Export] public Node3D ShieldPlaceholder { get; set; }
    [Export] public WeaponData WeaponData { get; set; }
    [Export] public Node3D WeaponPlaceholder { get; set; }
    [Export] public RayCast3D WeaponReachRaycast { get; set; }
    [Export] public Node3D WeaponSpawnPosition { get; set; }
    public override void _Ready()
    {
        if (WeaponData != null) EquipWeapon(WeaponData);
        if (ShieldData != null) EquipShield(ShieldData);
    }
    private EquipedItem CreateEquipped() => GD.Load<PackedScene>("res://scenes/equipment/equiped_item.tscn").Instantiate<EquipedItem>();
    private ThrownItem CreateThrown() => GD.Load<PackedScene>("res://scenes/equipment/thrown_item.tscn").Instantiate<ThrownItem>();
    public void EquipWeapon(WeaponData data, Transform3D? pickupTransform = null)
    {
        if (HasWeapon()) DropWeapon();
        WeaponData = (WeaponData)data.Duplicate();
        var weapon = CreateEquipped();
        weapon.WeaponData = WeaponData;
        weapon.IsAlwaysInFront = IsAlwaysInFront;
        WeaponPlaceholder.AddChild(weapon);
        var target = WeaponReachRaycast.TargetPosition;
        target.Z = -Mathf.Sqrt(WeaponData.Reach);
        WeaponReachRaycast.TargetPosition = target;
        if (IsLinkedToUi) GameEvents.Instance.EmitSignal(GameEvents.SignalName.WeaponChanged, WeaponData);
        AnimatePickup(weapon, pickupTransform);
    }
    public void EquipShield(ShieldData data, Transform3D? pickupTransform = null)
    {
        if (HasShield()) DropShield();
        ShieldData = (ShieldData)data.Duplicate();
        var shield = CreateEquipped();
        shield.ShieldData = ShieldData;
        shield.IsAlwaysInFront = IsAlwaysInFront;
        ShieldPlaceholder.AddChild(shield);
        if (IsLinkedToUi) GameEvents.Instance.EmitSignal(GameEvents.SignalName.ShieldChanged, ShieldData);
        AnimatePickup(shield, pickupTransform);
    }
    public void EquipFurniture(FurnitureData data, Transform3D? pickupTransform = null)
    {
        if (HasShield()) HideShield();
        if (HasWeapon()) HideWeapon();
        FurnitureData = (FurnitureData)data.Duplicate();
        var furniture = CreateEquipped();
        furniture.FurnitureData = FurnitureData;
        furniture.IsAlwaysInFront = IsAlwaysInFront;
        FurniturePlaceholder.AddChild(furniture);
        AnimatePickup(furniture, pickupTransform);
    }
    private void AnimatePickup(Node3D item, Transform3D? transform)
    {
        if (!transform.HasValue || transform.Value == Transform3D.Identity) return;
        item.GlobalTransform = transform.Value;
        var tween = item.CreateTween().SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
        tween.Parallel().TweenProperty(item, "position", Vector3.Zero, 0.4);
        tween.Parallel().TweenProperty(item, "rotation", Vector3.Zero, 0.2);
    }
    public bool HasShield() => ShieldData != null && ShieldPlaceholder.GetChildCount() > 0;
    public bool HasFurniture() => FurnitureData != null && FurniturePlaceholder.GetChildCount() > 0;
    public bool HasWeapon() => WeaponData != null && WeaponPlaceholder.GetChildCount() > 0;
    public void HideShield() => ShieldPlaceholder.Visible = false;
    public void ShowShield() => ShieldPlaceholder.Visible = true;
    public void HideWeapon() => WeaponPlaceholder.Visible = false;
    public void ShowWeapon() => WeaponPlaceholder.Visible = true;
    private static void RemoveHeld(Node3D placeholder)
    {
        var item = placeholder.GetChild(0);
        placeholder.RemoveChild(item);
        item.QueueFree();
    }
    private void SpawnThrown(ThrownItem item, Transform3D transform)
    {
        // Set the local transform before parenting so _Ready sees the correct launch basis.
        item.Transform = GameState.Instance.CurrentLevel.GlobalTransform.AffineInverse() * transform;
        GameState.Instance.CurrentLevel.AddChild(item);
    }
    public void ThrowWeapon(bool isBeingDropped = false)
    {
        if (!HasWeapon()) return;
        var item = CreateThrown();
        item.WeaponData = WeaponData;
        item.IsBeingDropped = isBeingDropped;
        SpawnThrown(item, isBeingDropped ? WeaponPlaceholder.GlobalTransform : WeaponSpawnPosition.GlobalTransform);
        WeaponData = null;
        RemoveHeld(WeaponPlaceholder);
        if (IsLinkedToUi) GameEvents.Instance.EmitSignal(GameEvents.SignalName.WeaponChanged, WeaponData);
    }
    public void ThrowFurniture(bool isBeingDropped = false)
    {
        if (!HasFurniture()) return;
        var item = CreateThrown();
        item.FurnitureData = FurnitureData;
        item.IsBeingDropped = isBeingDropped;
        SpawnThrown(item, FurniturePlaceholder.GlobalTransform);
        FurnitureData = null;
        RemoveHeld(FurniturePlaceholder);
        ShowWeapon(); ShowShield();
    }
    public void DropFurniture() => ThrowFurniture(true);
    public void DropWeapon() => ThrowWeapon(true);
    public void DropShield()
    {
        if (!HasShield()) return;
        var item = CreateThrown();
        item.ShieldData = ShieldData;
        item.IsBeingDropped = true;
        SpawnThrown(item, ShieldPlaceholder.GlobalTransform);
        ShieldData = null;
        RemoveHeld(ShieldPlaceholder);
        if (IsLinkedToUi) GameEvents.Instance.EmitSignal(GameEvents.SignalName.ShieldChanged, ShieldData);
    }
    public void ApplyWeaponDamage(int amount)
    {
        if (!HasWeapon()) return;
        WeaponData.DecreaseCondition(amount);
        if (WeaponData.Condition <= 0) DropWeapon();
        GameEvents.Instance.EmitSignal(GameEvents.SignalName.WeaponChanged, WeaponData);
    }
    public void ApplyShieldDamage(int amount)
    {
        if (!HasShield()) return;
        ShieldData.DecreaseCondition(amount);
        if (ShieldData.Condition <= 0) DropShield();
        GameEvents.Instance.EmitSignal(GameEvents.SignalName.ShieldChanged, ShieldData);
    }
}
