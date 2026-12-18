using Godot;
using System;

[GlobalClass]
public partial class World : Node3D
{
    [Signal]
    public delegate void FocusLostEventHandler();

    [Signal]
    public delegate void FocusGainedEventHandler();

    [Signal]
    public delegate void PoseRecenteredEventHandler();

    [Export]
    public int MaximumRefreshRate { get; set; } = 90;

    private BaseLevel _currentLevel;
    private OpenXRInterface _xrInterface;
    private bool _xrIsFocused;

    public override void _Ready()
    {
        InitializeXR();

        GameEvents.Instance.LevelRestarted += OnLevelRestarted;
        LoadLevel(0);
    }

    private void InitializeXR()
    {
        _xrInterface = XRServer.FindInterface("OpenXR") as OpenXRInterface;
        if (_xrInterface != null && (_xrInterface.IsInitialized() || _xrInterface.Initialize()))
        {
            GD.Print("OpenXR instantiated successfully.");
            var vp = GetViewport();

            // Enable XR on our viewport
            vp.UseXR = true;

            // Make sure v-sync is off, v-sync is handled by OpenXR
            DisplayServer.WindowSetVsyncMode(DisplayServer.VSyncMode.Disabled);

            // Enable VRS
            if (RenderingServer.GetRenderingDevice() != null)
            {
                vp.VrsMode = Viewport.VrsModeEnum.XR;
            }
            else if ((int)ProjectSettings.GetSetting("xr/openxr/foveation_level") == 0)
            {
                GD.PushWarning("OpenXR: Recommend setting Foveation level to High in Project Settings");
            }

            // Connect the OpenXR events
            _xrInterface.SessionBegun += OnOpenXRSessionBegun;
            _xrInterface.SessionVisible += OnOpenXRVisibleState;
            _xrInterface.SessionFocussed += OnOpenXRFocusedState;
            _xrInterface.SessionStopping += OnOpenXRStopping;
            _xrInterface.PoseRecentered += OnOpenXRPoseRecentered;
        }
        else
        {
            GD.PushWarning("OpenXR not instantiated! Running without active OpenXR session.");
        }
    }

    /// <summary>
    /// Handle OpenXR session ready
    /// </summary>
    private void OnOpenXRSessionBegun()
    {
        var currentRefreshRate = _xrInterface.DisplayRefreshRate;
        GD.Print(currentRefreshRate > 0.0F
            ? $"OpenXR: Refresh rate reported as {currentRefreshRate}"
            : "OpenXR: No refresh rate given by XR runtime");

        var newRate = currentRefreshRate;
        var availableRates = _xrInterface.GetAvailableDisplayRefreshRates();
        if (availableRates.Count == 0)
        {
            GD.Print("OpenXR: Target does not support refresh rate extension");
        }
        else if (availableRates.Count == 1)
        {
            newRate = (float)availableRates[0];
        }
        else
        {
            GD.Print("OpenXR: Available refresh rates: ", availableRates);
            foreach (float rate in availableRates)
            {
                if (rate > newRate && rate <= MaximumRefreshRate)
                {
                    newRate = rate;
                }
            }
        }

        if (currentRefreshRate != newRate)
        {
            GD.Print($"OpenXR: Setting refresh rate to {newRate}");
            _xrInterface.DisplayRefreshRate = newRate;
            currentRefreshRate = newRate;
        }

        if (currentRefreshRate > 0.0F)
        {
            Engine.PhysicsTicksPerSecond = (int)currentRefreshRate;
        }
    }

    /// <summary>
    /// Handle OpenXR visible state
    /// </summary>
    private void OnOpenXRVisibleState()
    {
        if (_xrIsFocused)
        {
            GD.Print("OpenXR lost focus");

            _xrIsFocused = false;
            GetTree().Paused = true;

            EmitSignal(SignalName.FocusLost);
        }
    }

    /// <summary>
    /// Handle OpenXR focused state
    /// </summary>
    private void OnOpenXRFocusedState()
    {
        GD.Print("OpenXR gained focus");
        _xrIsFocused = true;

        GetTree().Paused = false;

        EmitSignal(SignalName.FocusGained);
    }

    /// <summary>
    /// Handle OpenXR stopping state
    /// </summary>
    private void OnOpenXRStopping()
    {
        GD.Print("OpenXR is stopping");
    }

    /// <summary>
    /// Handle OpenXR pose recentered signal
    /// </summary>
    private void OnOpenXRPoseRecentered()
    {
        EmitSignal(SignalName.PoseRecentered);
    }

    public override void _ExitTree()
    {
        GameEvents.Instance.LevelRestarted -= OnLevelRestarted;
        ReleaseAudio(this);
    }

    private static void ReleaseAudio(Node node)
    {
        foreach (var child in node.GetChildren()) ReleaseAudio(child);
        if (node is AudioStreamPlayer3D player)
        {
            player.Stop();
            player.Stream = null;
        }
    }

    private void OnLevelRestarted() => LoadLevel(0);

    public void LoadLevel(int index)
    {
        if (index != 0) return;
        if (GodotObject.IsInstanceValid(_currentLevel))
        {
            RemoveChild(_currentLevel);
            _currentLevel.QueueFree();
        }
        _currentLevel = GD.Load<PackedScene>("res://scenes/levels/level_01_welcome.tscn").Instantiate<BaseLevel>();
        GameState.Instance.RegisterLevel(_currentLevel);
        AddChild(_currentLevel);
    }
}