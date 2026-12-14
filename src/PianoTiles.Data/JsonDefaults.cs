using System.Text.Json;
using System.Text.Json.Serialization;

namespace PianoTiles.Data;

/// <summary>Cấu hình JSON dùng chung: camelCase, enum dạng chuỗi, đọc không phân biệt hoa thường.</summary>
internal static class JsonDefaults
{
    public static readonly JsonSerializerOptions Options = Create();

    private static JsonSerializerOptions Create()
    {
        var options = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            PropertyNameCaseInsensitive = true,
            WriteIndented = true
        };
        options.Converters.Add(new JsonStringEnumConverter());
        return options;
    }
}
