using Godot;

[GlobalClass]
public partial class SpikesTrap : Area3D
{
    public override void _Ready() => BodyEntered += OnBodyEntered;
    private void OnBodyEntered(Node3D body)
    {
        // Death can spawn dropped equipment; wait until physics queries finish.
        Callable.From(() =>
        {
            if (!IsInstanceValid(this) || !IsInstanceValid(body)) return;
            if (body is Player player) player.TakeSpikeDamage(this);
            else if (body is Enemy enemy) enemy.TakeSpikeDamage(this);
        }).CallDeferred();
    }
}
