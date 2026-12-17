using System.Text.Json;
using Streaik.Responses;
using Streaik.Responses.Output;
using Streaik.Responses.Streaming;

internal static class PersistentReasoningCompatibilityTests
{
    private static readonly JsonSerializerOptions Json = ResponseJson.Default;

    internal static void Run()
    {
        const string settings = """{"experimental":{"persistent":{"deadline":"24h","future_deadline":true},"future_mode":{"value":7}},"summary":"auto"}""";
        const string output = """
            [
              {"type":"reasoning_deadline","id":"rd_1","deadline":"2026-12-08T14:00:00Z","reason":"activated","future":{"mode":"stateless"}},
              {"type":"current_time_reminder","id":"ctr_1","current_time":"2026-12-07T14:00:00Z"},
              {"type":"reasoning","id":"rs_1","summary":[],"encrypted_content":"opaque"},
              {"type":"clock_call","id":"cc_1","call_id":"clock_1"},
              {"type":"clock_call_output","id":"cco_1","call_id":"clock_1","output":"2026-12-07T14:20:00Z"},
              {"type":"message","id":"msg_1","role":"assistant","phase":"commentary","status":"completed","content":[{"type":"output_text","text":"Checking","annotations":[]}]},
              {"type":"function_call","id":"fc_1","call_id":"call_1","name":"lookup","arguments":"{}","status":"completed"},
              {"type":"future_item","id":"ft_1","payload":[0,null]}
            ]
            """;
        var expected = JsonSerializer.Deserialize<JsonElement>(output, Json);
        var result = JsonSerializer.Deserialize<ResponseResult>($$$"""{"id":"resp_1","output":{{{output}}},"status":"incomplete","incomplete_details":{"reason":"reasoning_deadline_exceeded"}}""", Json)!;
        var items = result.OutputItems.ToArray();
        Require(items[0] is ResponseReasoningDeadlineItem { Deadline: "2026-12-08T14:00:00Z", Reason: "activated" }
            && items[1] is ResponseCurrentTimeReminderItem { CurrentTime: "2026-12-07T14:00:00Z" }
            && items[2] is ResponseReasoningItem { EncryptedContent: "opaque" }
            && items[3] is ResponseClockCallItem { CallId: "clock_1" }
            && items[4] is ResponseClockCallOutputItem { CallId: "clock_1", Output: "2026-12-07T14:20:00Z" }
            && items[5] is ResponseInputMessage { Phase: "commentary" } && items[7] is ResponseUnknownInputItem,
            "Response output did not expose the native item types and timing fields.");

        foreach (var index in new[] { 0, 1, 3, 4 })
        {
            var raw = expected[index];
            var typed = raw.Deserialize<ResponseOutputItem>(Json)!;
            Require(typed is not ResponseUnknownOutputItem && JsonElement.DeepEquals(raw, JsonSerializer.SerializeToElement(typed, Json)),
                "Typed output must preserve the provider's timing item.");
            foreach (var kind in new[] { "added", "done" })
            {
                var frame = JsonSerializer.Deserialize<ResponseStreamPart>($$"""{"type":"response.output_item.{{kind}}","sequence_number":1,"output_index":{{index}},"item":{{raw}}}""", Json)!;
                Require(frame is ResponseStreamItemEvent { Item.TimingItem: { } timing } && timing.GetType() == items[index].GetType()
                    && JsonElement.DeepEquals(raw, JsonSerializer.SerializeToElement<ResponseInputItem>(timing, Json))
                    && JsonElement.DeepEquals(raw, JsonSerializer.SerializeToElement(frame, Json).GetProperty("item")),
                    "SSE timing items must expose the same typed data without changing the wire item.");
            }
        }

        const string toolResult = """{"type":"function_call_output","call_id":"call_1","output":"ok"}""";
        var update = $$"""{"type":"configuration_update","reasoning":{{settings}}}""";
        var reasoning = JsonSerializer.Deserialize<Reasoning>(settings, Json)!;
        Require(reasoning.Experimental?.Persistent is { Deadline: "24h" } && reasoning.Effort is null,
            "Typed Persistent settings must omit fixed effort.");
        var input = items.Append(JsonSerializer.Deserialize<ResponseInputItem>(toolResult, Json)!)
            .Append(JsonSerializer.Deserialize<ResponseInputItem>(update, Json)!).ToArray();
        var request = new ResponseRequest { Model = "fixture", Background = false, Store = false, Stream = true,
            Include = ["reasoning.encrypted_content"], Tools = [new() { Type = "clock" }], Reasoning = reasoning, Input = new(input) };
        var wire = JsonSerializer.SerializeToElement(request, Json);
        Require(JsonElement.DeepEquals(JsonSerializer.Deserialize<JsonElement>(settings), wire.GetProperty("reasoning"))
            && wire.GetProperty("tools")[0].GetProperty("type").GetString() == "clock"
            && !wire.GetProperty("store").GetBoolean() && !wire.GetProperty("background").GetBoolean()
            && !wire.TryGetProperty("previous_response_id", out _), "Stateless settings did not round-trip.");
        var replay = wire.GetProperty("input");
        Require(expected.EnumerateArray().Select((item, index) => JsonElement.DeepEquals(item, replay[index])).All(same => same)
            && JsonElement.DeepEquals(JsonSerializer.Deserialize<JsonElement>(toolResult), replay[items.Length])
            && JsonElement.DeepEquals(JsonSerializer.Deserialize<JsonElement>(update), replay[items.Length + 1]),
            "Prior output, tool result, and explicit configuration update must stay in order.");

        var terminal = JsonSerializer.Deserialize<ResponseStreamPart>($$"""{"type":"response.incomplete","response":{{JsonSerializer.Serialize(result, Json)}}}""", Json);
        Require(terminal is ResponseIncompleteEvent incomplete
            && incomplete.Response.IncompleteDetails?.GetProperty("reason").GetString() == "reasoning_deadline_exceeded"
            && JsonElement.DeepEquals(expected, JsonSerializer.SerializeToElement(incomplete.Response, Json).GetProperty("output")),
            "The terminal deadline-expiry event must keep its native reason and output.");
    }

    private static void Require(bool condition, string error)
    {
        if (!condition) throw new InvalidOperationException(error);
    }
}
