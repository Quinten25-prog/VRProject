using Godot;
using System;

public partial class GameState : Node
{
    public static GameState Instance { get; private set; }
    private readonly System.Collections.Generic.Dictionary<Door.KeyColor, bool> _currentKeys = new();
    public BaseLevel CurrentLevel { get; private set; }
    public Player CurrentPlayer { get; private set; }
    public override void _EnterTree() => Instance = this;
    public bool HasKey(Door.KeyColor color) => _currentKeys.TryGetValue(color, out bool value) && value;
    public void UseKey(Door.KeyColor color)
    {
        _currentKeys[color] = false;
        GameEvents.Instance.EmitSignal(GameEvents.SignalName.CurrentKeysChanged, (int)color);
    }
    public void ObtainKey(Door.KeyColor color)
    {
        _currentKeys[color] = true;
        GameEvents.Instance.EmitSignal(GameEvents.SignalName.CurrentKeysChanged, (int)color);
    }
    public void RegisterLevel(BaseLevel level) { CurrentLevel = level; _currentKeys.Clear(); }
    public void RegisterPlayer(Player player) => CurrentPlayer = player;
}
