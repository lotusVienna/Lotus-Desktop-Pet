using LotusDesktopPet.Animation;

namespace LotusDesktopPet.Characters;

public sealed class CharacterPack
{
    public CharacterPack(CharacterManifest manifest, string rootDirectory)
    {
        Manifest = manifest;
        RootDirectory = rootDirectory;
    }

    public CharacterManifest Manifest { get; }
    public string RootDirectory { get; }
    public string Id => Manifest.Id;
    public string DisplayName => Manifest.DisplayName;

    public bool TryGetAnimation(string name, out AnimationClip clip)
    {
        if (Manifest.Animations.TryGetValue(name, out var animation))
        {
            clip = new AnimationClip(
                name,
                animation.Directory,
                animation.Fps,
                animation.Loop,
                "*.png",
                animation.Frames);
            return true;
        }

        clip = null!;
        return false;
    }
}
