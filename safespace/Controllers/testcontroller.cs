using Microsoft.AspNetCore.Mvc;
using safespace.Services;

namespace safespace.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class TestChatController : ControllerBase
    {
        private readonly ChatbotService _chatbotService;

        public TestChatController(ChatbotService chatbotService)
        {
            _chatbotService = chatbotService;
        }

        [HttpPost]
        public async Task<IActionResult> Test([FromBody] string message)
        {
            var result = await _chatbotService.GetAiPredictionAsync(message);

            return Ok(result);
        }
    }
}