using System.Text.Json;
using System.Text.Json.Serialization;

namespace Streaik.Responses;

public sealed class InputVideoReferencePart : ResponseContentPart
{
    public InputVideoReferencePart() => Type = "input_video_reference";

    [JsonPropertyName("execution")]
    public string? Execution { get; set; }

    [JsonPropertyName("file_id")]
    public string? FileId { get; set; }

    [JsonPropertyName("video_id")]
    public string? VideoId { get; set; }
}

public abstract class ResponseVideoItem : ResponseInputItem
{
    [JsonPropertyName("id")]
    public string? Id { get; set; }

    [JsonPropertyName("call_id")]
    public string? CallId { get; set; }

    [JsonPropertyName("execution")]
    public string? Execution { get; set; }
}

public abstract class ResponseVideoCallItem : ResponseVideoItem
{
    [JsonPropertyName("file_id")]
    public string? FileId { get; set; }

    [JsonPropertyName("video_id")]
    public string? VideoId { get; set; }
}

public sealed class ResponseVideoMetadataCallItem : ResponseVideoCallItem
{
    public ResponseVideoMetadataCallItem() => Type = "video_metadata_call";
}

public sealed class ResponseVideoReadCallItem : ResponseVideoCallItem
{
    public ResponseVideoReadCallItem() => Type = "video_read_call";

    [JsonPropertyName("status")]
    public string? Status { get; set; }

    [JsonPropertyName("start_seconds")]
    public double? StartSeconds { get; set; }

    [JsonPropertyName("end_seconds")]
    public double? EndSeconds { get; set; }

    [JsonPropertyName("compression")]
    public double? Compression { get; set; }

    [JsonPropertyName("modalities")]
    public IReadOnlyList<string>? Modalities { get; set; }

    [JsonPropertyName("frames")]
    public JsonElement? Frames { get; set; }
}

public abstract class ResponseVideoOutputItem : ResponseVideoItem
{
    // The native protocol accepts a payload object or a diagnostic string.
    [JsonPropertyName("output")]
    public JsonElement? Output { get; set; }
}

public sealed class ResponseVideoMetadataCallOutputItem : ResponseVideoOutputItem
{
    public ResponseVideoMetadataCallOutputItem() => Type = "video_metadata_call_output";
}

public sealed class ResponseVideoReadCallOutputItem : ResponseVideoOutputItem
{
    public ResponseVideoReadCallOutputItem() => Type = "video_read_call_output";

    [JsonPropertyName("status")]
    public string? Status { get; set; }
}
