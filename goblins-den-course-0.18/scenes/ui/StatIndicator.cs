using Godot;
using System;

[GlobalClass]
public partial class StatIndicator : ColorRect
{
    public void Refresh(int currentValue, int maxValue)
    {
        var bar = GetNode<TextureRect>("%ProgressBar");
        float percent = maxValue > 0 ? (float)currentValue / maxValue * 100 : 0;
        bar.Size = new Vector2(percent, bar.Size.Y);
        bar.Modulate = percent > 75 ? Colors.LimeGreen : percent > 50 ? Colors.GreenYellow : percent > 25 ? Colors.DarkOrange : Colors.DarkRed;
    }
}
