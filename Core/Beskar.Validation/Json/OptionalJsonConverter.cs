using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using Beskar.Validation.Contracts.Models;

namespace Beskar.Validation.Json;

/// <summary>
/// NativeAOT-compatible <see cref="JsonConverter{T}"/> for <see cref="Optional{T}"/> distinguishing omitted properties, explicit JSON <c>null</c>, and concrete values.
/// </summary>
public sealed class OptionalJsonConverter<T> : JsonConverter<Optional<T>>
{
   /// <inheritdoc />
   public override bool HandleNull => true;

   /// <inheritdoc />
   public override Optional<T> Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
   {
      if (reader.TokenType == JsonTokenType.Null)
      {
         return Optional<T>.Null();
      }

      var typeInfo = (JsonTypeInfo<T>)options.GetTypeInfo(typeof(T));
      var value = JsonSerializer.Deserialize(ref reader, typeInfo);
      return value is null ? Optional<T>.Null() : Optional<T>.Of(value);
   }

   /// <inheritdoc />
   public override void Write(Utf8JsonWriter writer, Optional<T> value, JsonSerializerOptions options)
   {
      if (!value.HasValue)
      {
         writer.WriteNullValue();
         return;
      }

      var typeInfo = (JsonTypeInfo<T>)options.GetTypeInfo(typeof(T));
      JsonSerializer.Serialize(writer, value.Value, typeInfo);
   }
}
