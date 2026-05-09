// System.Text.Json is NOT in Unity's default BCL (NetStandard 2.1) —
// the user has to bring it in via NuGetForUnity, a manual DLL drop, or by
// targeting a build that ships it (e.g. server-side .NET 6+). To opt in,
// add `QCORE_USE_SYSTEM_TEXT_JSON` to Project Settings → Player → Other
// Settings → Scripting Define Symbols. Without that flag this file
// compiles to nothing so the package builds cleanly on stock Unity.

#if QCORE_USE_SYSTEM_TEXT_JSON
using System;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace QCore.Math.Json
{
    /// <summary>
    /// System.Text.Json converter for <see cref="TycoonNumber"/>.
    /// Serializes as a canonical string ("1.23e10", "ee15", etc.) for
    /// human-readable saves that round-trip with break_eternity.js.
    /// </summary>
    /// <example>
    /// Register globally:
    /// <code>
    /// var opts = new JsonSerializerOptions
    /// {
    ///     Converters = { new TycoonNumberSystemTextConverter() }
    /// };
    /// </code>
    /// </example>
    public sealed class TycoonNumberSystemTextConverter : JsonConverter<TycoonNumber>
    {
        public override TycoonNumber Read(
            ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (reader.TokenType == JsonTokenType.Null) return default;
            if (reader.TokenType == JsonTokenType.Number)
            {
                if (reader.TryGetDouble(out double d)) return TycoonNumber.FromDouble(d);
                throw new JsonException("Cannot read TycoonNumber from non-double number.");
            }
            if (reader.TokenType == JsonTokenType.String)
            {
                string s = reader.GetString();
                if (TycoonNumber.TryParse(s, out var n)) return n;
                throw new JsonException($"Cannot parse TycoonNumber from '{s}'.");
            }
            throw new JsonException($"Unexpected token {reader.TokenType} for TycoonNumber.");
        }

        public override void Write(
            Utf8JsonWriter writer, TycoonNumber value, JsonSerializerOptions options)
        {
            writer.WriteStringValue(value.ToInvariantString());
        }
    }
}
#endif
