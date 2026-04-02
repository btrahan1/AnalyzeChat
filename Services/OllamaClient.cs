using System.Net.Http.Json;
using System.Text.Json;

namespace AnalyzeChat.Services;

public class OllamaClient
{
    private readonly HttpClient _httpClient;
    private const string ProxyBaseUrl = "http://localhost:5000"; // AnalyzeThis Proxy

    public OllamaClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<string> GenerateResponseAsync(string model, string prompt, double? temperature = null, int? topK = null, bool? overrideJson = null)
    {
        var options = new Dictionary<string, object>();
        if (temperature.HasValue) options["temperature"] = temperature.Value;
        if (topK.HasValue) options["top_k"] = topK.Value;

        var request = new
        {
            model = model,
            prompt = prompt,
            stream = false,
            format = (overrideJson == true) ? "json" : null,
            options = options.Count > 0 ? options : null
        };

        try
        {
            var response = await _httpClient.PostAsJsonAsync($"{ProxyBaseUrl}/api/generate", request);
            
            if (!response.IsSuccessStatusCode)
            {
                var errorBody = await response.Content.ReadAsStringAsync();
                return $"Proxy Error ({response.StatusCode}): {errorBody}";
            }

            var jsonResponse = await response.Content.ReadAsStringAsync();
            if (string.IsNullOrWhiteSpace(jsonResponse)) return "Error: Received empty response from proxy.";

            using var doc = JsonDocument.Parse(jsonResponse);
            if (doc.RootElement.TryGetProperty("response", out var respProp))
            {
                return respProp.GetString() ?? "Response text was null.";
            }
            
            return "Error: Proxy returned JSON but 'response' property was missing.";
        }
        catch (Exception ex)
        {
            return $"Connection Error: {ex.Message}";
        }
    }
}
