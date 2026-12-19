#if GODOT_IOS
using System.Text.Json;
using System.Text.Json.Serialization;

namespace BlastCircuit.App;

// NativeAOT must compile the collection and nullable converters used by the
// stage preview, primitive manifest, match protocol and playtest reports.
[JsonSerializable(typeof(JsonElement?))]
[JsonSerializable(typeof(JsonElement[]))]
[JsonSerializable(typeof(long[]))]
[JsonSerializable(typeof(double[]))]
[JsonSerializable(typeof(List<string>))]
[JsonSerializable(typeof(long?))]
[JsonSerializable(typeof(Dictionary<string,string>))]
[JsonSerializable(typeof(int[]))]
[JsonSerializable(typeof(float?))]
[JsonSerializable(typeof(int?))]
[JsonSerializable(typeof(object[]))]
[JsonSerializable(typeof(List<object>))]
[JsonSerializable(typeof(IEnumerable<object>))]
[JsonSerializable(typeof(string[]))]
internal partial class AppleJsonContext:JsonSerializerContext
{
    // Playtest events have anonymous payloads. NativeAOT cannot instantiate the
    // parameterized constructor converters that reflection selects even for writes.
    internal static readonly JsonSerializerOptions ReportOptions = new()
    {
        Converters = { new ReportObjectWriter() }
    };

    private sealed class ReportObjectWriter : JsonConverter<object>
    {
        public override bool CanConvert(Type type) =>
            type.IsDefined(typeof(System.Runtime.CompilerServices.CompilerGeneratedAttribute), false) &&
            type.Name.StartsWith("<>f__AnonymousType", StringComparison.Ordinal);

        public override object Read(ref Utf8JsonReader reader, Type type, JsonSerializerOptions options) =>
            throw new NotSupportedException();

        public override void Write(Utf8JsonWriter writer, object value, JsonSerializerOptions options)
        {
            writer.WriteStartObject();
            foreach (var property in value.GetType().GetProperties())
            {
                writer.WritePropertyName(property.Name);
                JsonSerializer.Serialize(writer, property.GetValue(value), options);
            }
            writer.WriteEndObject();
        }
    }
}
#endif
