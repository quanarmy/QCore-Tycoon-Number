// Newtonsoft.Json converter. Lives in its own assembly so the reference
// to Newtonsoft.Json is conditional on the package actually being
// installed — see QCore.Math.Json.Newtonsoft.asmdef.

using System;
using Newtonsoft.Json;

namespace QCore.Math.Json
{
    /// <summary>
    /// Newtonsoft.Json converter. Serializes a <see cref="TycoonNumber"/>
    /// as a canonical string round-tripping with break_eternity.js.
    /// </summary>
    public sealed class TycoonNumberNewtonsoftConverter : JsonConverter<TycoonNumber>
    {
        public override TycoonNumber ReadJson(JsonReader reader, Type objectType,
            TycoonNumber existingValue, bool hasExistingValue, JsonSerializer serializer)
        {
            if (reader.TokenType == JsonToken.Null) return default;
            if (reader.TokenType == JsonToken.Float || reader.TokenType == JsonToken.Integer)
            {
                double d = Convert.ToDouble(reader.Value);
                return TycoonNumber.FromDouble(d);
            }
            if (reader.TokenType == JsonToken.String)
            {
                string s = (string)reader.Value;
                if (TycoonNumber.TryParse(s, out var n)) return n;
                throw new JsonSerializationException($"Cannot parse TycoonNumber: {s}");
            }
            throw new JsonSerializationException(
                $"Unexpected token {reader.TokenType} for TycoonNumber.");
        }

        public override void WriteJson(JsonWriter writer, TycoonNumber value, JsonSerializer serializer)
        {
            writer.WriteValue(value.ToInvariantString());
        }
    }
}
