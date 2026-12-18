using Godot;
using System;

[GlobalClass]
public partial class EnemyStateImpaling : EnemyState
{
    public override void _EnterTree()
    {
        Enemy.Health.CurrentLife = 0;
        GameEvents.Instance.EmitSignal(GameEvents.SignalName.ImpactFelt, (int)GameEvents.ImpactIntensity.Medium);
        AudioManager.Instance.Play("impale", Enemy.ActionAudioStreamPlayer);
        var item = GD.Load<PackedScene>("res://scenes/equipment/equiped_item.tscn").Instantiate<EquipedItem>();
        item.WeaponData = Data.ThrownItem.WeaponData;
        Enemy.PhysicalBoneTorso.AddChild(item);
        var transform = item.GlobalTransform;
        transform.Basis = Data.ThrownItemBasis;
        item.GlobalTransform = transform;
        item.TranslateObjectLocal(item.WeaponData.ImpaleLocalTranslation);
        item.RotateObjectLocal(Vector3.Up, item.WeaponData.ImpaleLocalRotation);
        Data.ThrownItem.QueueFree();
        var impulse = Data.ThrownItemBasis * Vector3.Forward * 100 + Vector3.Up * 100;
        FxHelper.Instance.CreateBloodFx(Enemy.PhysicalBoneHead.GlobalTransform);
        Transition(Enemy.State.Dying, new EnemyStateData().SetImpulse(impulse));
    }
}
