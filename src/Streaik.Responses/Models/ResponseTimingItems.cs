using System.Text.Json;
using System.Text.Json.Serialization;

namespace Streaik.Responses;

public sealed class ReasoningExperimental
{
    [JsonPropertyName("persistent")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public ReasoningPersistent? Persistent { get; set; }

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? AdditionalProperties { get; set; }
}

public sealed class ReasoningPersistent
{
    [JsonPropertyName("deadline")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Deadline { get; set; }

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? AdditionalProperties { get; set; }
}

/// <summary>Provider timing records can be replayed inline without executing a local tool.</summary>
public abstract class ResponseTimingItem : ResponseInputItem
{
    [JsonPropertyName("id")]
    public string? Id { get; set; }

    public static bool IsTimingType(string? type) => type is "reasoning_deadline" or "current_time_reminder" or "clock_call" or "clock_call_output";
}

public sealed class ResponseReasoningDeadlineItem : ResponseTimingItem
{
    public ResponseReasoningDeadlineItem() => Type = "reasoning_deadline";

    [JsonPropertyName("deadline")]
    public string? Deadline { get; set; }

    [JsonPropertyName("reason")]
    public string? Reason { get; set; }
}

public sealed class ResponseCurrentTimeReminderItem : ResponseTimingItem
{
    public ResponseCurrentTimeReminderItem() => Type = "current_time_reminder";

    [JsonPropertyName("current_time")]
    public string? CurrentTime { get; set; }
}

public sealed class ResponseClockCallItem : ResponseTimingItem
{
    public ResponseClockCallItem() => Type = "clock_call";

    [JsonPropertyName("call_id")]
    public string? CallId { get; set; }
}

public sealed class ResponseClockCallOutputItem : ResponseTimingItem
{
    public ResponseClockCallOutputItem() => Type = "clock_call_output";

    [JsonPropertyName("call_id")]
    public string? CallId { get; set; }

    [JsonPropertyName("output")]
    public string? Output { get; set; }
}
