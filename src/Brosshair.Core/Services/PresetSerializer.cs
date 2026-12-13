using System.Text.Json;
using System.Text.Json.Serialization;
using Brosshair.Core.Models;

namespace Brosshair.Core.Services;

public sealed class PresetImportException : Exception
{
    public PresetImportException(string message) : base(message) { }
    public PresetImportException(string message, Exception inner) : base(message, inner) { }
}

public sealed class PresetExportEnvelope
{
    public int SchemaVersion { get; set; } = 1;
    public DateTimeOffset ExportedUtc { get; set; } = DateTimeOffset.UtcNow;
    public string Application { get; set; } = "Brosshair";
    public List<Preset> Presets { get; set; } = new();
}

/// <summary>Preset JSON with validation, malformed input protection and import normalization.</summary>
public static class PresetSerializer
{
    public static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.Never,
        Converters = { new JsonStringEnumConverter() }
    };

    public static string SerializePreset(Preset preset)
    {
        ArgumentNullException.ThrowIfNull(preset);
        return JsonSerializer.Serialize(preset, Options);
    }

    public static string SerializeExport(IEnumerable<Preset> presets)
    {
        var envelope = new PresetExportEnvelope { Presets = presets.Select(p => p.Clone()).ToList() };
        return JsonSerializer.Serialize(envelope, Options);
    }

    public static Preset DeserializePreset(string json)
    {
        var list = DeserializeImport(json);
        return list.Count > 0 ? list[0] : throw new PresetImportException("Dosya bir nişangah hazır ayarı içermiyor.");
    }

    /// <summary>
    /// Accepts an export envelope, a single preset object, or an array of presets. All imported
    /// presets are forced to custom (never built-in) and receive new unique ids.
    /// </summary>
    public static List<Preset> DeserializeImport(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
            throw new PresetImportException("Seçilen dosya boş.");

        JsonDocument document;
        try
        {
            document = JsonDocument.Parse(json, new JsonDocumentOptions { AllowTrailingCommas = true, CommentHandling = JsonCommentHandling.Skip });
        }
        catch (JsonException ex)
        {
            throw new PresetImportException("Dosya geçerli JSON değil. Eksik virgül veya parantez olup olmadığını kontrol et.", ex);
        }

        using (document)
        {
            var root = document.RootElement;
            List<Preset> parsed;

            try
            {
                if (root.ValueKind == JsonValueKind.Array)
                {
                    var items = root.Deserialize<List<Preset>>(Options) ?? [];
                    parsed = items;
                }
                else if (root.ValueKind == JsonValueKind.Object && root.TryGetProperty("presets", out var presetsProperty))
                {
                    parsed = presetsProperty.Deserialize<List<Preset>>(Options) ?? [];
                }
                else if (root.ValueKind == JsonValueKind.Object)
                {
                    var single = root.Deserialize<Preset>(Options);
                    parsed = single is null ? [] : [single];
                }
                else
                {
                    throw new PresetImportException("JSON kökü bir hazır ayar, hazır ayar dizisi veya dışa aktarma dosyası olmalı.");
                }
            }
            catch (JsonException ex)
            {
                throw new PresetImportException("Hazır ayar verisi bozuk veya desteklenmeyen değerler içeriyor.", ex);
            }

            if (parsed.Count == 0)
                throw new PresetImportException("Dosyada hazır ayar bulunamadı.");

            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var result = new List<Preset>();
            foreach (var preset in parsed)
            {
                if (preset is null) continue;
                preset.Style ??= CrosshairStyle.CreateDefault();
                preset.Name = string.IsNullOrWhiteSpace(preset.Name) ? "İçe aktarılan nişangah" : preset.Name.Trim();
                if (preset.Name.Length > Preset.MaxNameLength) preset.Name = preset.Name[..Preset.MaxNameLength];

                preset.Id = string.IsNullOrWhiteSpace(preset.Id) || seen.Contains(preset.Id)
                    ? Guid.NewGuid().ToString("N")
                    : preset.Id;
                seen.Add(preset.Id);

                preset.IsBuiltIn = false;
                preset.SortOrder = 0;
                preset.Category = string.IsNullOrWhiteSpace(preset.Category) ? PresetCategories.Custom : preset.Category.Trim();
                preset.Description ??= string.Empty;
                if (preset.Description.Length > Preset.MaxDescriptionLength)
                    preset.Description = preset.Description[..Preset.MaxDescriptionLength];
                preset.Style.ClampInPlace();
                result.Add(preset);
            }

            if (result.Count == 0)
                throw new PresetImportException("Dosyada kullanılabilir hazır ayar bulunamadı.");
            return result;
        }
    }
}
