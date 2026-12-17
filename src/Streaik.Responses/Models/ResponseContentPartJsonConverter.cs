
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Streaik.Responses;


public sealed class ResponseContentPartJsonConverter : JsonConverter<ResponseContentPart>
{
    public override ResponseContentPart Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        using var doc = JsonDocument.ParseValue(ref reader);
        var root = doc.RootElement;

        if (!root.TryGetProperty("type", out var typeEl) || typeEl.ValueKind != JsonValueKind.String)
            throw new JsonException("Content part is missing required 'type'.");

        var type = typeEl.GetString();

        return type switch
        {
            "input_text" => root.Deserialize<InputTextPart>(options)
                          ?? throw new JsonException("Failed to deserialize input_text."),
            "output_text" => root.Deserialize<OutputTextPart>(options)
                          ?? throw new JsonException("Failed to deserialize output_text."),
            "refusal" => root.Deserialize<RefusalContentPart>(options)
                         ?? throw new JsonException("Failed to deserialize refusal."),
            "input_image" => root.Deserialize<InputImagePart>(options)
                          ?? throw new JsonException("Failed to deserialize input_image."),
            "input_file" => root.Deserialize<InputFilePart>(options)
                          ?? throw new JsonException("Failed to deserialize input_file."),
            "input_audio" => root.Deserialize<InputAudioPart>(options)
                          ?? throw new JsonException("Failed to deserialize input_audio."),
            "input_video_reference" => root.Deserialize<InputVideoReferencePart>(options)
                          ?? throw new JsonException("Failed to deserialize input_video_reference."),
            _ => root.Deserialize<ResponseUnknownContentPart>(options)
                 ?? throw new JsonException($"Could not preserve content part type '{type}'.")
        };
    }

    public override void Write(Utf8JsonWriter writer, ResponseContentPart value, JsonSerializerOptions options)
    {
        switch (value)
        {
            case InputTextPart t:
                JsonSerializer.Serialize(writer, t, options);
                return;
            case OutputTextPart t:
                JsonSerializer.Serialize(writer, t, options);
                return;
            case RefusalContentPart refusal:
                JsonSerializer.Serialize(writer, refusal, options);
                return;
            case InputImagePart i:
                JsonSerializer.Serialize(writer, i, options);
                return;
            case InputFilePart f:
                JsonSerializer.Serialize(writer, f, options);
                return;
            case InputAudioPart audio:
                JsonSerializer.Serialize(writer, audio, options);
                return;
            case InputVideoReferencePart video:
                JsonSerializer.Serialize(writer, video, options);
                return;
            case ResponseUnknownContentPart unknown:
                JsonSerializer.Serialize(writer, unknown, options);
                return;
            default:
                throw new JsonException($"Unsupported content part: {value.GetType().Name}");
        }
    }
}
