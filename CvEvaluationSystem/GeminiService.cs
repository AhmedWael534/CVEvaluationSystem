using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace CvEvaluationSystem
{
    public class GeminiService
    {
        private readonly string _apiKey;
        private readonly HttpClient _httpClient;

        public GeminiService(IConfiguration config, HttpClient httpClient)
        {
            _apiKey = config["GeminiApiKey"];
            if (string.IsNullOrWhiteSpace(_apiKey))
                throw new Exception("API Key is missing from appsettings.json!");

            _httpClient = httpClient;
        }

        // 1. Get Embeddings (Vector DB Bypass)
        public async Task<float[]> GetEmbeddingAsync(string text)
        {
            return Enumerable.Repeat(0.01f, 768).ToArray();
        }

        // 2. Evaluate CV (Real AI with Smart Retry)
        public async Task<string> EvaluateCvAsync(string cvText, string rulesContext, string country)
        {
            // Models to try in order of preference
            var modelsToTry = new[] { "gemini-2.5-flash", "gemini-2.0-flash", "gemini-1.5-flash", "gemini-pro" };
            Exception lastError = null;

            var cleanRules = JsonSerializer.Serialize(rulesContext);
            var cleanCv = JsonSerializer.Serialize(cvText);

            var jsonPayload = $@"
            {{
                ""contents"": [
                    {{
                        ""parts"": [
                            {{
                                ""text"": ""System: You are an expert HR AI.\nContext Rules: {cleanRules.Trim('"')}\n\nUser CV: {cleanCv.Trim('"')}\nCandidate Country: {country}\n\nTask: Evaluate the CV strictly based on the Context Rules. Calculate a score (0-100) and suggest 3 relevant jobs with average salary in {country}.\n\nOutput ONLY valid JSON in this exact format:\n{{ \""score\"": 85, \""jobs\"": [ {{ \""title\"": \""Software Developer\"", \""salary\"": \""20k EGP\"" }} ] }}""
                            }}
                        ]
                    }}
                ]
            }}";

            var content = new StringContent(jsonPayload, Encoding.UTF8, "application/json");

            // loop through models and try each one until we get a successful response
            foreach (var model in modelsToTry)
            {
                try
                {
                    var url = $"https://generativelanguage.googleapis.com/v1beta/models/{model}:generateContent?key={_apiKey}";
                    var response = await _httpClient.PostAsync(url, content);
                    var jsonString = await response.Content.ReadAsStringAsync();

                    if (response.IsSuccessStatusCode)
                    {
                        var node = JsonNode.Parse(jsonString);
                        var text = node["candidates"][0]["content"]["parts"][0]["text"].ToString();
                        return text.Replace("```json", "").Replace("```", "").Trim();
                    }
                    else
                    {
                        lastError = new Exception($"Error with {model}: {response.StatusCode} - {jsonString}");
                    }
                }
                catch (Exception ex)
                {
                    lastError = ex;
                }
            }

            // if all models fail, throw the last error encountered
            throw new Exception("All generation models failed. Last error: " + lastError?.Message);
        }
    }
}