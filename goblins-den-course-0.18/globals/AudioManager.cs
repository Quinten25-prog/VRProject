using Godot;
using System;

public partial class AudioManager : Node3D
{
    public static AudioManager Instance { get; private set; }
    [Export] public Godot.Collections.Array<AudioStream> SoundFiles { get; set; } = new();
    private readonly System.Collections.Generic.Dictionary<string, AudioStream> _cachedSfx = new();
    private AudioStreamPlayer3D _music;
    public override void _EnterTree() => Instance = this;
    public override void _Ready()
    {
        _music = GetNode<AudioStreamPlayer3D>("%AudioStreamPlayer3D");
        foreach (var stream in SoundFiles)
            _cachedSfx[System.IO.Path.GetFileNameWithoutExtension(stream.ResourcePath)] = stream;
    }
    public void StartMusic() => _music.Play();
    public void Play(string filename, AudioStreamPlayer3D audioPlayer)
    {
        if (_cachedSfx.TryGetValue(filename, out var stream))
        {
            audioPlayer.Stream = stream;
            audioPlayer.PitchScale = (float)GD.RandRange(0.85, 1.15);
            audioPlayer.Play();
        }
        else GD.PushError($"sound not found: {filename}");
    }
}
