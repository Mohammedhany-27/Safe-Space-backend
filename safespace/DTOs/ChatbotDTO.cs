using System.Text.Json.Serialization;

namespace safespace.DTOs
{
    public class AiResult
    {
        [JsonPropertyName("input")]
        public string input { get; set; }
        [JsonPropertyName("output")]
        public Dictionary<string, float> output { get; set; }
        [JsonPropertyName("language")]
        public string language { get; set; }
    }

    public class ChatMessageDTO
    {
        public string User { get; set; }
        public string Message { get; set; }
    }
}
