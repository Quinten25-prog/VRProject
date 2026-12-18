using Godot;
using System;

[GlobalClass]
public partial class UI : CanvasLayer
{
    private StatIndicator _health, _weapon, _shield;
    public override void _Ready()
    {
        _health = GetNode<StatIndicator>("%HealthIndicator");
        _weapon = GetNode<StatIndicator>("%WeaponIndicator");
        _shield = GetNode<StatIndicator>("%ShieldIndicator");
        var events = GameEvents.Instance;
        events.PlayerHurt += OnPlayerHurt;
        events.PlayerDead += OnPlayerDead;
        events.LevelRestarted += OnLevelRestart;
        events.PlayerSpawned += OnPlayerSpawned;
        events.ShieldChanged += OnShieldChanged;
        events.WeaponChanged += OnWeaponChanged;
        events.PossibleActionChanged += OnPossibleActionChanged;
        events.CurrentKeysChanged += OnCurrentKeysChanged;
    }
    public override void _ExitTree()
    {
        var events = GameEvents.Instance;
        events.PlayerHurt -= OnPlayerHurt;
        events.PlayerDead -= OnPlayerDead;
        events.LevelRestarted -= OnLevelRestart;
        events.PlayerSpawned -= OnPlayerSpawned;
        events.ShieldChanged -= OnShieldChanged;
        events.WeaponChanged -= OnWeaponChanged;
        events.PossibleActionChanged -= OnPossibleActionChanged;
        events.CurrentKeysChanged -= OnCurrentKeysChanged;
    }
    private void OnPlayerHurt(Player player)
    {
        _health.Refresh(player.Health.CurrentLife, player.Health.MaxLife);
        var tween = CreateTween();
        var vignette = GetNode<Panel>("%HurtVignette");
        tween.TweenProperty(vignette, "modulate:a", 1.0, 0.1);
        tween.TweenProperty(vignette, "modulate:a", 0.0, 0.1);
    }
    private void OnPlayerDead() => CreateTween().TweenProperty(GetNode<ColorRect>("%DeathScreen"), "modulate", Colors.White, 0.5).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
    private void OnLevelRestart()
    {
        GetNode<ColorRect>("%DeathScreen").Modulate = Colors.Transparent;
        OnCurrentKeysChanged(Door.KeyColor.None);
        OnPossibleActionChanged("");
    }
    private void OnPlayerSpawned(Player player)
    {
        _health.Refresh(player.Health.CurrentLife, player.Health.MaxLife);
        OnCurrentKeysChanged(Door.KeyColor.None);
    }
    private void OnWeaponChanged(WeaponData data)
    {
        GetNode<TextureRect>("%WeaponIcon").Visible = _weapon.Visible = data != null;
        if (data != null) _weapon.Refresh(data.Condition, data.MaxCondition);
    }
    private void OnShieldChanged(ShieldData data)
    {
        GetNode<TextureRect>("%ShieldIcon").Visible = _shield.Visible = data != null;
        if (data != null) _shield.Refresh(data.Condition, data.MaxCondition);
    }
    private void OnPossibleActionChanged(string action)
    {
        GetNode<ColorRect>("%ActionPanel").Visible = !string.IsNullOrEmpty(action);
        GetNode<Label>("%ActionLabel").Text = action;
    }
    private void OnCurrentKeysChanged(Door.KeyColor color)
    {
        var container = GetNode<HBoxContainer>("%KeyContainer");
        foreach (var child in container.GetChildren()) { container.RemoveChild(child); child.QueueFree(); }
        foreach (Door.KeyColor key in Enum.GetValues<Door.KeyColor>())
        {
            if (!GameState.Instance.HasKey(key) || key == Door.KeyColor.None) continue;
            var texture = GD.Load<PackedScene>("res://scenes/ui/key_texture.tscn").Instantiate<TextureRect>();
            container.AddChild(texture);
            texture.Modulate = Door.ColorMap[key];
        }
    }
}
