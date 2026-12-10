using System.Text.Json;
using Streaik.Responses;

internal static class NativeMetadataCompatibilityTests
{
    internal static void Run()
    {
        AsyncInlineHistory();
        foreach (var value in new[] { "null", "{}", "[]", "false", "9007199254740993", "{\"nested\":[1,true,null]}" })
        {
            var source = JsonSerializer.Deserialize<JsonElement>("{\"model\":\"test\",\"input\":\"hello\",\"metadata\":{\"openai\":\"application\"},\"future\":" + value + "}");
            var request = source.Deserialize<ResponseRequest>(ResponseJson.Default)!;
            var replay = JsonSerializer.SerializeToElement(request, ResponseJson.Default);
            if (!JsonElement.DeepEquals(source.GetProperty("future"), request.AdditionalProperties!["future"])
                || !JsonElement.DeepEquals(source.GetProperty("future"), replay.GetProperty("future"))
                || !JsonElement.DeepEquals(source.GetProperty("metadata"), replay.GetProperty("metadata"))
                || replay.TryGetProperty("openai", out _))
                throw new InvalidOperationException("Native metadata and unknown root properties must round-trip independently: " + value);
        }
    }

    private static void AsyncInlineHistory()
    {
        const string json = """
            {"model":"gpt-6-astra","store":false,"tools":[{"type":"function","name":"lookup","async":true,"parameters":{"type":"object"}}],
              "input":[{"role":"user","content":"Look it up"},
                {"type":"reasoning","id":"rs_1","summary":[],"encrypted_content":"opaque"},
                {"type":"function_call","name":"lookup","call_id":"call_lookup","id":"fc_1","async":true,"arguments":"{}","status":"completed"},
                {"type":"message","role":"assistant","id":"msg_1","status":"completed","content":[{"type":"output_text","text":"Looking it up","annotations":[]}]},
                {"type":"custom_tool_call","name":"custom","call_id":"call_custom","async":true,"input":"look up"},
                {"type":"function_call_output","call_id":"call_lookup","output":"Found it"},
                {"type":"custom_tool_call_output","call_id":"call_custom","output":"Also found it"}]}
            """;
        var request = JsonSerializer.Deserialize<ResponseRequest>(json, ResponseJson.Default)!;
        var replay = JsonSerializer.SerializeToElement(request, ResponseJson.Default);
        var input = replay.GetProperty("input");
        if (replay.GetProperty("store").GetBoolean() || replay.TryGetProperty("previous_response_id", out _)
            || !replay.GetProperty("tools")[0].GetProperty("async").GetBoolean()
            || input[1].GetProperty("encrypted_content").GetString() != "opaque"
            || !input[2].GetProperty("async").GetBoolean() || !input[4].GetProperty("async").GetBoolean()
            || input[3].GetProperty("role").GetString() != "assistant"
            || input[2].GetProperty("call_id").GetString() != input[5].GetProperty("call_id").GetString()
            || input[4].GetProperty("call_id").GetString() != input[6].GetProperty("call_id").GetString())
            throw new InvalidOperationException("Async call items and late results must retain inline order and identity without storage.");
    }
}
