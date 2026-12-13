#if GODOT_IOS
using System.Text.Json.Serialization;

namespace BlastCircuit.App;

// NativeAOT must compile the collection and nullable converters used by the
// stage preview, primitive manifest and shared reflection-based match protocol.
[JsonSerializable(typeof(long?))]
[JsonSerializable(typeof(Dictionary<string,string>))]
[JsonSerializable(typeof(int[]))]
[JsonSerializable(typeof(float?))]
[JsonSerializable(typeof(int?))]
[JsonSerializable(typeof(object[]))]
[JsonSerializable(typeof(List<object>))]
[JsonSerializable(typeof(IEnumerable<object>))]
[JsonSerializable(typeof(string[]))]
internal partial class AppleJsonContext:JsonSerializerContext {}
#endif
