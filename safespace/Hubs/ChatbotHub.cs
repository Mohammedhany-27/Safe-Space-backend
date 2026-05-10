using Microsoft.AspNetCore.SignalR;
using safespace.Data;
using safespace.Services;
using safespace.Model;
using safespace.DTOs;
using Microsoft.EntityFrameworkCore;
namespace safespace.Hubs
{
    public class ChatbotHub :Hub
    {
        private readonly ChatbotService _chatbotService;
        private readonly AppDbContext _context;

        public ChatbotHub(ChatbotService chatbotService, AppDbContext context)
        {
            _chatbotService = chatbotService;
            _context = context;
        }
        public async Task SendMessage(string userMessage)
        {
            Console.WriteLine($"USER MESSAGE = {userMessage}");

            await Clients.Caller.SendAsync(
                "ReceiveMessage",
                "User",
                userMessage
            );

            var lowerMessage = userMessage.ToLower();

            if (lowerMessage.Contains("safe space") ||
                lowerMessage.Contains("website") ||
                lowerMessage.Contains("site"))
            {
                await Clients.Caller.SendAsync(
                    "ReceiveMessage",
                    "Chatbot",
                    "Welcome to SafeSpace! We are your dedicated digital sanctuary. I am your AI companion, here to support and guide you through our platform whenever you need it."
                );

                return;
            }

            if (lowerMessage.Contains("book") ||
                lowerMessage.Contains("session"))
            {
                await Clients.Caller.SendAsync(
                    "ReceiveMessage",
                    "Chatbot",
                    "You can book a session by visiting the doctors page, choosing a therapist, then selecting the suitable session time."
                );

                return;
            }
            if (lowerMessage.Contains("حجز") ||
                lowerMessage.Contains("احجز سيشن")|| lowerMessage.Contains("بحجز"))
            {
                await Clients.Caller.SendAsync(
                    "ReceiveMessage",
                    "Chatbot",
                    "تقدر تحجز سيشن من صفحه الدكاترة تختار الدكتور المناسب وتدخل الصفحه بتاعته وتختار المعاد المناسب تحجز فيه"
                );

                return;
            }

            var aiResult = await _chatbotService.GetAiPredictionAsync(userMessage);

            if (aiResult == null || aiResult.output == null)
            {
                Console.WriteLine("AI RESULT IS NULL");

                await Clients.Caller.SendAsync(
                    "ReceiveMessage",
                    "Chatbot",
                    "I can't understand, can you tell me more"
                );

                return;
            }

            var detectedTags = aiResult.output.Keys
               .Select(t => t.ToLower())
               .ToList();

            Console.WriteLine("Detected Tags:");

            foreach (var tag in detectedTags)
            {
                Console.WriteLine(tag);
            }

            var responses = await _context.ChatBotResponces
                .Where(r =>
                    detectedTags.Contains(r.Intent.ToLower()) ||
                    detectedTags.Contains(r.Type.ToLower()) ||
                    detectedTags.Contains(r.Emotion.ToLower())
                )
                .ToListAsync();

            string botReply =
                aiResult.language == "AR"
                ? "أنا بسمعك، ممكن تحكي أكتر؟"
                : "I'm listening, can you tell me more?";

            if (responses.Any())
            {
                var random = new Random();

                botReply = responses[random.Next(responses.Count)].Response;
            }

            await Clients.Caller.SendAsync(
                "ReceiveMessage",
                "Chatbot",
                botReply
            );
        }
    }
}

