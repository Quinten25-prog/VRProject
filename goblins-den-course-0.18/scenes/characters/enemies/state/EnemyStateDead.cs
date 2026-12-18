using Godot;
using System;

[GlobalClass]
public partial class EnemyStateDead : EnemyState
{
    public override void _EnterTree()
    {
        foreach (var child in Enemy.SkeletonSimulator.GetChildren())
            if (child is PhysicalBone3D bone)
                PhysicsServer3D.BodySetState(bone.GetRid(), PhysicsServer3D.BodyState.Sleeping, true);
    }
    public override bool CanDie() => false;
}
