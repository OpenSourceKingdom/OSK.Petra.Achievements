using System.Text.Json;

namespace OSK.Petra.Achievements.Storage.Local.Internal.Documents;

internal class ProgressDocument
{
    public string Type { get; set; } = string.Empty;

    public JsonElement Data { get; set; }
}
