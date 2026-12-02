namespace LotusDesktopPet.Characters;

public sealed class CharacterManifest
{
    public string Id { get; set; } = "";
    public string DisplayName { get; set; } = "";
    public string DefaultAnimation { get; set; } = "idle";
    public string RenderMode { get; set; } = "frames";
    public string? RigFile { get; set; }
    public Dictionary<string, AnimationManifest> Animations { get; set; } = new(StringComparer.OrdinalIgnoreCase);
}

public sealed class AnimationManifest
{
    public string Directory { get; set; } = "";
    public int Fps { get; set; } = 8;
    public bool Loop { get; set; } = true;
    public List<string> Frames { get; set; } = [];
}
