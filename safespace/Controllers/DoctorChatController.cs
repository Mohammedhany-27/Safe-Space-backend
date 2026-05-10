using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using safespace.Data;
using System.Security.Claims;

namespace safespace.Controllers
{
    [Authorize(Roles = "Doctor")]
    [ApiController]
    [Route("api/[controller]")]
    public class DoctorChatController : ControllerBase
    {
        private readonly AppDbContext _context;

        public DoctorChatController(AppDbContext context)
        {
            _context = context;
        }

        [HttpGet("MyRecentChats")]
        public async Task<IActionResult> MyRecentChats()
        {
            var doctorIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);

            if (doctorIdClaim == null)
                return Unauthorized();

            var doctorId = int.Parse(doctorIdClaim.Value);

            var cutoff = safespace.Model.Date.GetEgyptTime().AddHours(-24);

            var chats = await _context.Chat
                .Where(c =>
                    c.DoctorId == doctorId &&
                    c.LastMessageTime >= cutoff &&
                    !string.IsNullOrWhiteSpace(c.LastMessage) &&
                    c.Messages.Any(m => m.senderId == c.PatientProfileId)
                )
                .OrderByDescending(c => c.LastMessageTime)
                .Select(c => new
                {
                    ChatId = c.id,
                    PatientId = c.PatientProfileId,
                    PatientName = c.User.DisplayName,
                    //PatientEmail = c.User.Email,
                    LastMessage = c.LastMessage,
                    Time = c.LastMessageTime.ToString("hh:mm tt")
                })
                .ToListAsync();

            var result = chats.Select(c =>
            {
                var name = c.PatientName ?? "";

                return new
                {
                    c.ChatId,
                    c.PatientId,
                    c.PatientName,
                    //c.PatientEmail,
                    PatientInitial = string.IsNullOrWhiteSpace(name)
                        ? ""
                        : char.ToUpper(name.Trim()[0]).ToString(),
                    c.LastMessage,
                    c.Time
                };
            });

            return Ok(result);
        }

        [HttpGet("Messages/{chatId}")]
        public async Task<IActionResult> GetMessages(int chatId)
        {
            var doctorIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);

            if (doctorIdClaim == null)
                return Unauthorized();

            var doctorId = int.Parse(doctorIdClaim.Value);

            var chat = await _context.Chat
                .Include(c => c.User)
                .FirstOrDefaultAsync(c => c.id == chatId && c.DoctorId == doctorId);

            if (chat == null)
                return NotFound("Chat not found");

            var cutoff = safespace.Model.Date.GetEgyptTime().AddHours(-24);

            var messages = await _context.Message
                .Where(m => m.chatId == chatId &&
                    (m.sendAt >= cutoff || m.IsSaved == true))
                .OrderBy(m => m.sendAt)
                .Select(m => new
                {
                    MessageId = m.id,
                    ChatId = m.chatId,
                    SenderId = m.senderId,
                    IsFromPatient = m.senderId == chat.PatientProfileId,
                    Text = m.MessageText,
                    Time = m.sendAt.ToString("hh:mm tt"),
                    m.isRead,
                    m.IsSaved
                })
                .ToListAsync();
            var name = chat.User?.DisplayName ?? "";
            var patientInitial = string.IsNullOrWhiteSpace(name)
                                 ? ""
                                 : char.ToUpper(name.Trim()[0]).ToString();
            return Ok(new
            {
                PatientName = name,
                PatientInitial = patientInitial,
                Messages = messages
            });
        }
    }
}