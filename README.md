# streaik-responses

.NET contracts and HTTP helpers for the OpenAI Responses API. They cover text and multimodal input, output items, tool calls and streaming events. [streaik-providers](https://github.com/Streaik/streaik-providers) uses the library in its provider integrations.

## Example request

```json
{
  "model": "gpt-5.4-mini",
  "input": "Say hi",
  "stream": true
}
```
