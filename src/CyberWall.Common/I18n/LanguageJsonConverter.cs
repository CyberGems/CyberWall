using System.Text.Json;
using System.Text.Json.Serialization;

namespace CyberWall.Common.I18n;

/// <summary>
/// Persists <see cref="Lang"/> as its code (<c>en</c>, <c>es</c>, <c>pt-BR</c>…)
/// so a settings file stays readable and survives reordering the registry.
/// Files written before the six-language migration stored the old
/// <c>Lang { Es, En }</c> enum as a number, so those values are still accepted
/// on read and map to Spanish and English respectively.
/// </summary>
public sealed class LanguageJsonConverter : JsonConverter<Lang>
{
    public override Lang Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        switch (reader.TokenType)
        {
            case JsonTokenType.String:
                return Languages.Find(reader.GetString()) ?? Languages.Default;

            case JsonTokenType.Number when reader.TryGetInt32(out var legacy):
                // Legacy enum order: 0 = Es, 1 = En.
                return legacy switch
                {
                    0 => Languages.Spanish,
                    1 => Languages.English,
                    _ => Languages.Default
                };

            case JsonTokenType.Null:
                return Languages.Default;
        }

        throw new JsonException($"Cannot read a language from token {reader.TokenType}.");
    }

    public override void Write(Utf8JsonWriter writer, Lang value, JsonSerializerOptions options) =>
        writer.WriteStringValue((value ?? Languages.Default).Code);
}
