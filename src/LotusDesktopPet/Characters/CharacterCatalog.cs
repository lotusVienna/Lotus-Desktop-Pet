using System.IO;
using System.Linq;
using System.Text.Json;

namespace LotusDesktopPet.Characters;

/// <summary>Discovers replaceable character packs without coupling the desktop shell to one character.</summary>
public sealed class CharacterCatalog
{
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };
    private readonly Dictionary<string, CharacterPack> _characters = new(StringComparer.OrdinalIgnoreCase);

    public CharacterCatalog(string? rootDirectory = null)
    {
        RootDirectory = rootDirectory ?? Path.Combine(AppContext.BaseDirectory, "Assets", "Characters");
        Load();
    }

    public string RootDirectory { get; }
    public IReadOnlyCollection<CharacterPack> All => _characters.Values;

    public CharacterPack? Find(string? id) =>
        !string.IsNullOrWhiteSpace(id) && _characters.TryGetValue(id, out var pack) ? pack : null;

    private void Load()
    {
        _characters.Clear();
        if (!Directory.Exists(RootDirectory)) return;

        foreach (var directory in Directory.EnumerateDirectories(RootDirectory))
        {
            var manifestPath = Path.Combine(directory, "character.json");
            if (!File.Exists(manifestPath)) continue;

            try
            {
                var manifest = JsonSerializer.Deserialize<CharacterManifest>(File.ReadAllText(manifestPath), JsonOptions);
                if (manifest is null || string.IsNullOrWhiteSpace(manifest.Id) ||
                    !string.Equals(Path.GetFileName(directory), manifest.Id, StringComparison.OrdinalIgnoreCase) ||
                    string.IsNullOrWhiteSpace(manifest.DisplayName) || manifest.Animations.Count == 0)
                    continue;

                var safeAnimations = new Dictionary<string, AnimationManifest>(StringComparer.OrdinalIgnoreCase);
                foreach (var pair in manifest.Animations)
                {
                    var animation = pair.Value;
                    if (string.IsNullOrWhiteSpace(pair.Key) || string.IsNullOrWhiteSpace(animation.Directory)) continue;
                    if (Path.IsPathRooted(animation.Directory) || animation.Directory.Split(new[] { Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar }, StringSplitOptions.RemoveEmptyEntries).Any(p => p == "..")) continue;
                    animation.Fps = Math.Clamp(animation.Fps, 1, 60);
                    animation.Frames = (animation.Frames ?? [])
                        .Where(frame => !string.IsNullOrWhiteSpace(frame) && !Path.IsPathRooted(frame) &&
                            !frame.Contains("..", StringComparison.Ordinal) && frame.EndsWith(".png", StringComparison.OrdinalIgnoreCase))
                        .ToList();
                    safeAnimations[pair.Key] = animation;
                }

                manifest.Animations = safeAnimations;
                if (manifest.Animations.Count == 0) continue;
                _characters[manifest.Id] = new CharacterPack(manifest, directory);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
            {
                // A broken optional character pack must not prevent the default pet from starting.
            }
        }
    }
}
