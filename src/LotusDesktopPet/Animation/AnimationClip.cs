namespace LotusDesktopPet.Animation;

public sealed record AnimationClip(
    string Name,
    string Directory,
    int FramesPerSecond,
    bool Loop,
    string? FilePattern = null,
    IReadOnlyList<string>? Frames = null)
{
    public string Pattern => FilePattern ?? "*.png";
}
