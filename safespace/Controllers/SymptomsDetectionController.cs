using Microsoft.AspNetCore.Mvc;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using safespace.DTOs;
using Microsoft.Identity.Client;
using Microsoft.AspNetCore.SignalR.Protocol;

namespace safespace.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class SymptomsDetectionController : ControllerBase
    {
        private readonly IConfiguration _config;
        private readonly HttpClient _httpClient;
        public SymptomsDetectionController(IConfiguration config)
        {
            _config = config;
            _httpClient = new HttpClient();
        }
        [HttpPost("GenerateQuestion")]
        public async Task<IActionResult> Generate([FromBody] MoodDto request)
        {
            var prompt = $@"
                User moods: {string.Join(", ", request.Mood)}
                Generate 7 short mental health symptom statements.
                IMPORTANT:
                - Each statement should describe a feeling, behavior, or symptom.
                - The user will select the statements they relate to.
                - Do NOT generate questions.
                - Do NOT generate yes/no format.
                - Return ONLY a JSON array of strings.

                Example:
                [
                  ""I feel emotionally drained"",
                  ""I struggle to sleep"",
                  ""I avoid talking to people""
                ]";
                /*User mood: {request.Mood}
                Generate 7 yes/no mental health symptoms questions.
                Return ONLY a plain JSON array of strings.
                Example: [""question1"", ""question2""]";*/

            var apiKey = _config["Gemini:ApiKey"];
            //var url = $"https://generativelanguage.googleapis.com/v1beta/models/gemini-1.5-pro:generateContent?key={apiKey}";
            var url = $"https://generativelanguage.googleapis.com/v1beta/models/gemini-2.5-flash:generateContent?key={apiKey}";
            //var url = $"https://generativelanguage.googleapis.com/v1beta/models/gemini-1.5-flash:generateContent?key={apiKey}";
            //var url = $"https://generativelanguage.googleapis.com/v1/models/gemini-1.5-flash:generateContent?key={apiKey}";            
            //var url = $"https://generativelanguage.googleapis.com/v1beta/models/gemini-pro:generateContent?key={apiKey}";
            var body = new
            {
                contents = new[]
                {
                    new { parts = new[] { new { text = prompt } } }
                }
            };
            var options = new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase
            };
            var jsonBody = JsonSerializer.Serialize(body, options);
            var response = await _httpClient.PostAsync(url,
                new StringContent(jsonBody, Encoding.UTF8, "application/json"));

            if (!response.IsSuccessStatusCode)
            {
                var errorContent = await response.Content.ReadAsStringAsync();
                return BadRequest(new { message = "Gemini Error", detail = errorContent });
            }

            var result = await response.Content.ReadAsStringAsync();
            var geminiData = JsonSerializer.Deserialize<GeminiResponseDto>(result);
            var Json = geminiData?.candidates?[0]?.content?.parts?[0]?.text;
            Json = Json?.Replace("```json", "").Replace("```", "").Trim();

            return Ok(Json);
        }
        [HttpPost("Analyze")]
        public async Task<IActionResult> Analyze([FromBody] DetectionDto request)
        {
            var prompt = $@"
                Analyze these selected symptoms:
                {{string.Join("", "", request.Analyze)}}

                The user moods are:
                {{string.Join("", "", request.Moods)}}

                Return ONLY JSON:
                {{
                  ""condition"":"""",
                  ""severity"":"""",
                  ""message"":""""
                }}";
                /*Analyze these answers: {request.Analyze}. 
                The original mood was: {request.Mood}.
                Return ONLY a JSON object with these fields:
                {{
                  ""condition"": ""brief title"",
                  ""severity"": ""Low/Moderate/Severe"",
                  ""message"": ""2 lines of advice""
                }}";*/

            var apiKey = _config["Gemini:ApiKey"];
            var url = $"https://generativelanguage.googleapis.com/v1beta/models/gemini-2.5-flash:generateContent?key={apiKey}";

            var body = new
            {
                contents = new[] { new { parts = new[] { new { text = prompt } } } }
            };

            var response = await _httpClient.PostAsync(url,
            new StringContent(System.Text.Json.JsonSerializer.Serialize(body),
            System.Text.Encoding.UTF8,"application/json"));

            if (!response.IsSuccessStatusCode)
            {
                var errorContent = await response.Content.ReadAsStringAsync();
                return BadRequest(new { message = "Gemini Error", detail = errorContent });
            }

            var result = await response.Content.ReadAsStringAsync();
            var geminiData = JsonSerializer.Deserialize<GeminiResponseDto>(result);
            var Json = geminiData?.candidates?[0]?.content?.parts?[0]?.text;
            Json = Json?.Replace("```json", "").Replace("```", "").Trim();

            return Ok(Json);
        }
    }
}
