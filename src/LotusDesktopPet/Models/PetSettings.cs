namespace LotusDesktopPet.Models;

public sealed class PetSettings
{
    public string CharacterId { get; set; } = "yunara";
    public double Scale { get; set; } = 1.0;
    public bool AlwaysOnTop { get; set; } = true;
    public bool ShowSpeechBubble { get; set; } = true;
    public bool StartWithWindows { get; set; }
    public double? Left { get; set; }
    public double? Top { get; set; }
}
