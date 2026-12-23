using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using Beskar.Validation.Contracts.Models;

namespace Beskar.Validation.Json;

/// <summary>
/// NativeAOT-compatible <see cref="JsonConverter{T}"/> for <see cref="Patch{T}"/> distinguishing omitted properties, explicit JSON <c>null</c>, and concrete values.
/// </summary>
public sealed class PatchJsonConverter<T> : JsonConverter<Patch<T>>
{
   /// <inheritdoc />
   public override bool HandleNull => true;

   /// <inheritdoc />
   public override Patch<T> Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
   {
      if (reader.TokenType == JsonTokenType.Null)
      {
         return Patch<T>.Null();
      }

      var typeInfo = (JsonTypeInfo<T>)options.GetTypeInfo(typeof(T));
      var value = JsonSerializer.Deserialize(ref reader, typeInfo);
      return value is null ? Patch<T>.Null() : Patch<T>.Of(value);
   }

   /// <inheritdoc />
   public override void Write(Utf8JsonWriter writer, Patch<T> value, JsonSerializerOptions options)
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
