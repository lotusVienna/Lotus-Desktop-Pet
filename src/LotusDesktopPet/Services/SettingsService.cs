using System.IO;
using System.Linq;
using System.Text.Json;
using LotusDesktopPet.Models;

namespace LotusDesktopPet.Services;

public sealed class SettingsService
{
    private readonly string _directory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "LotusDesktopPet");
    private string FilePath => Path.Combine(_directory, "settings.json");
    private string LegacyFilePath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "LotusYunaraPet", "settings.json");

    public PetSettings Load()
    {
        try
        {
            if (File.Exists(FilePath)) return JsonSerializer.Deserialize<PetSettings>(File.ReadAllText(FilePath)) ?? new PetSettings();
            // One-time compatibility migration from the previous product identity.
            if (File.Exists(LegacyFilePath))
            {
                var legacy = JsonSerializer.Deserialize<PetSettings>(File.ReadAllText(LegacyFilePath)) ?? new PetSettings();
                Save(legacy);
                return legacy;
            }
        }
        catch { }
        return new PetSettings();
    }

    public void Save(PetSettings settings)
    {
        Directory.CreateDirectory(_directory);
        var temp = FilePath + ".tmp";
        File.WriteAllText(temp, JsonSerializer.Serialize(settings, new JsonSerializerOptions { WriteIndented = true }));
        File.Move(temp, FilePath, true);
    }
}
