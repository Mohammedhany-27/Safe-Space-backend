using safespace.Data;
using safespace.DTOs;
using System.Net.Http.Json;
using safespace.Model;
namespace safespace.Services
{
    public class ChatbotService
    {
        private readonly HttpClient _httpClient;
        private readonly string _flaskUrl = "https://3liaa.pythonanywhere.com/predict";
        public ChatbotService(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        public async Task<AiResult?> GetAiPredictionAsync(string message)
        {
            try
            {
                //var response = await _httpClient.PostAsJsonAsync("http://127.0.0.1:5000/predict", new { message });
                var response = await _httpClient.PostAsJsonAsync(_flaskUrl, new { message = message });
                /*if (response.IsSuccessStatusCode)
                {
                    return await response.Content.ReadFromJsonAsync<AiResult>();
                }*/
                Console.WriteLine($"STATUS = {response.StatusCode}");
                var content = await response.Content.ReadAsStringAsync();
                Console.WriteLine($"CONTENT = {content}");

                if (response.IsSuccessStatusCode)
                {
                    var result = await response.Content.ReadFromJsonAsync<AiResult>();

                    Console.WriteLine("DESERIALIZATION SUCCESS");

                    return result;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"ERROR = {ex.Message}");
            }

            return null;
        }
    }
    /*public class AiResult
    {
        public List<string> Tags { get; set; } = new();
        public string Language { get; set; } = "";
        public string ResponseAr { get; set; } = "";
    }*/

    // الكلاس اللي بيستقبل شكل الـ JSON من الفلاسك بتاعك
    public class FlaskPredictionResult
    {
        public string input { get; set; }
        public Dictionary<string, float> output { get; set; } // الكلمة ونسبة الاحتمال
        public string language { get; set; }
    }
}
