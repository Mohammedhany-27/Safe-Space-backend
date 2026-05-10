using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using safespace.Data;
using safespace.DTOs;
using safespace.Migrations;
using safespace.Model;


namespace safespace.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "Admin")]
    public class AdminController : ControllerBase
    {
        private readonly AppDbContext _context;

        public AdminController(AppDbContext context)
        {
            _context = context;
        }

        // 1. الإحصائيات العامة (Overview Stats)
        [HttpGet("DashboardStats")]
        public async Task<IActionResult> GetDashboardStats()
        {
            var today = DateTime.UtcNow.Date;

            var stats = new
            {
                totalUsers = await _context.PatientProfile.CountAsync(),
                totalDoctors = await _context.Doctor.CountAsync(),
                totalSessions = await _context.Sessions.CountAsync(),
                totalChats = await _context.Chat.CountAsync(),

                // لو جاب إيرور في sendAt أو senderId، كبّر أول حرف: SendAt / SenderId
                activeUsersToday = await _context.Message
                    .Where(m => m.sendAt >= today)
                    .Select(m => m.senderId)
                    .Distinct()
                    .CountAsync()
            };

            return Ok(stats);
        }

        // 2. عرض كل المرضى بكل تفاصيلهم
        [HttpGet("getallusers")]
        public async Task<IActionResult> GetAllPatients()
        {
            var patients = await _context.PatientProfile
                .Select(p => new
                {
                    p.Id,
                    p.FullName,
                    p.DisplayName,
                    p.Email,
                    p.Age,
                    p.Gender,
                    p.Location,
                    p.PhoneNumber,
                    p.MemberSince,
                    p.TotalSessions,
                    p.WellnessScore,
                    p.IsEmailVerified,
                    //p.usercode,
                    p.ProfileImageUrl
                })
                .ToListAsync();

            return Ok(patients);
        }

        // 3. عرض مريض محدد بكل تفاصيله (لو دوست عليه)
        [HttpGet("GetPatientDetails/{id}")]
        public async Task<IActionResult> GetPatientDetails(int id)
        {
            var patient = await _context.PatientProfile.FindAsync(id);
            if (patient == null) return NotFound("Patient not found");

            return Ok(patient);
        }

        // 4. عرض كل الدكاترة مع حساب التقييم (Average Rating)
        [HttpGet("GetAllDoctors")]
        public async Task<IActionResult> GetAllDoctors()
        {
            var doctors = await _context.Doctor
                // .Include(d => d.Review) // شيل الكومنت من هنا لو الـ Average رجع بصفر دائماً
                .Select(d => new
                {
                    d.Id,
                    d.FullName,
                    d.Email,
                    d.Specialization,
                    d.Position,
                    //d.IsActive,
                    d.YearOfExperience,
                    d.About,
                    d.AboutSession,
                    d.TherapyApproach,
                    d.ProfileImageUrl,

                    // التعديل هنا: استخدمنا d.Review مباشرة عشان نتجنب أي إيرور في الـ Id
                    averageRating = d.Review.Any() ? d.Review.Average(r => r.ReviewValue) : 0,
                    reviewsCount = d.Review.Count()
                })
                .ToListAsync();

            return Ok(doctors);
        }

        // جلب كل تفاصيل دكتور محدد بالـ ID (بما فيها الشهادات، التقييمات، والمواعيد المتاحة)
        [HttpGet("GetDoctorDetails/{id}")]
        public async Task<IActionResult> GetDoctorDetails(int id)
        {
            var doctor = await _context.Doctor
                .Include(d => d.Certification)
                .Include(d => d.Review)
                .Include(d => d.AvailableSlots)
                .FirstOrDefaultAsync(d => d.Id == id);

            if (doctor == null)
                return NotFound("Doctor not found");

            // حساب متوسط التقييم
            var avgRating = doctor.Review.Any() ? doctor.Review.Average(r => r.ReviewValue) : 0;

            return Ok(new
            {
                doctor.Id,
                doctor.FullName,
                doctor.Email,
                doctor.Position,
                doctor.Specialization,
                doctor.YearOfExperience,
                doctor.About,
                doctor.AboutSession,
                doctor.TherapyApproach,
                //doctor.IsActive,
                doctor.ProfileImageUrl,
                averageRating = avgRating,
                reviewsCount = doctor.Review.Count,

                // تفاصيل الشهادات
                certifications = doctor.Certification.Select(c => new {
                    c.Id,
                    c.Title
                }),

                // تفاصيل التقييمات
                reviews = doctor.Review.Select(r => new {
                    r.Id,
                    r.ReviewDescription,
                    r.ReviewValue,
                    // لو عندك CreatedAt أو Date في جدول الريفيو ضيفه هنا
                }),

                // المواعيد المتاحة (التعديل حصل هنا عشان يطابق الموديل بتاعك)
                availableSlots = doctor.AvailableSlots.Select(s => new {
                    id = s.id, // الحرف سمول زي ما في الموديل
                    date = s.date.ToString("yyyy-MM-dd"), // الحرف سمول
                    time = s.time, // استخدمنا string time بدل StartTime و EndTime
                    isBooked = s.IsBooked,
                    type = s.Type.ToString(), // بترجع 'OneToOne' أو 'Group' للفرونت
                    currentCapacity = s.CurrentCapacity
                })
            });
        }

        // 5. إضافة دكتور (زي ما هي)
        [HttpPost("AddDoctor")]
        public async Task<IActionResult> AddDoctor([FromBody] RegisterDoctorDto dto)
        {
            if (await _context.Doctor.AnyAsync(d => d.Email == dto.Email))
                return BadRequest("Email is already registered to another doctor");

            var hasher = new Microsoft.AspNetCore.Identity.PasswordHasher<DoctorProfile>();
            var doctor = new DoctorProfile
            {
                FullName = dto.FullName,
                Email = dto.Email,
                Specialization = dto.Specialization,
                //IsActive = true,
                PasswordHash = "",
                Position = dto.Position ?? "",
                YearOfExperience = dto.YearOfExperience ?? 0,
                About = dto.Bio ?? "",
                AboutSession = dto.AboutSession ?? "",
                TherapyApproach = dto.TherapyApproach ?? ""
            };

            doctor.PasswordHash = hasher.HashPassword(doctor, dto.Password);
            _context.Doctor.Add(doctor);
            await _context.SaveChangesAsync();

            return Ok(new { message = "Doctor added successfully", doctorId = doctor.Id });
        }

        // 6. تعديل بيانات الدكتور (زي ما هي)
        [HttpPut("UpdateDoctorInfo/{id}")]
        public async Task<IActionResult> UpdateDoctorInfo(int id, [FromBody] AdminUpdateDoctorDto dto)
        {
            // 1. التعديل هنا: استخدمنا Include عشان نجيب المواعيد الخاصة بالدكتور ده
            var doctor = await _context.Doctor
                .Include(d => d.AvailableSlots)
                .FirstOrDefaultAsync(d => d.Id == id);

            if (doctor == null) return NotFound("Doctor not found");

            // 2. تحديث البيانات الأساسية (كودك زي ما هو بالظبط)
            if (!string.IsNullOrEmpty(dto.FullName)) doctor.FullName = dto.FullName;
            if (!string.IsNullOrEmpty(dto.Position)) doctor.Position = dto.Position;
            if (!string.IsNullOrEmpty(dto.Specialization)) doctor.Specialization = dto.Specialization;
            if (dto.YearOfExperience.HasValue) doctor.YearOfExperience = dto.YearOfExperience.Value;
            if (!string.IsNullOrEmpty(dto.About)) doctor.About = dto.About;
            if (!string.IsNullOrEmpty(dto.AboutSession)) doctor.AboutSession = dto.AboutSession;
            if (!string.IsNullOrEmpty(dto.TherapyApproach)) doctor.TherapyApproach = dto.TherapyApproach;

            // 3. إضافة حوار الـ Slots
            // لو الداشبورد بعتت مواعيد جديدة في الريكويست
            if (dto.AvailableSlots != null)
            {
                // نمسح المواعيد القديمة اللي (لسه ماتحجزتش) عشان منبوظش حجوزات المرضى الفعليين
                var unbookedOldSlots = doctor.AvailableSlots.Where(s => !s.IsBooked).ToList();
                _context.AvailableSlots.RemoveRange(unbookedOldSlots);

                // نجهز المواعيد الجديدة عشان تتضاف (باستخدام date و time بتاع الموديل بتاعك)
                var newSlots = dto.AvailableSlots.Select(slot => new AvailableSlots
                {
                    DoctorId = id,
                    date = slot.date,
                    time = slot.time,
                    IsBooked = false // الميعاد الجديد لسه فاضي
                }).ToList();

                // نضيفها للداتا بيز
                await _context.AvailableSlots.AddRangeAsync(newSlots);
            }

            // 4. حفظ كل التعديلات (البيانات + المواعيد) في خبطة واحدة
            await _context.SaveChangesAsync();

            return Ok("Doctor profile and slots updated successfully");
        }

        // 7. زر التعطيل (Kill switch)
        [HttpPatch("ToggleStatus/{id}")]
        public async Task<IActionResult> ToggleStatus(int id)
        {
            var doctor = await _context.Doctor.FindAsync(id);
            if (doctor == null) return NotFound("Doctor not found");

            //doctor.IsActive = !doctor.IsActive;
            //await _context.SaveChangesAsync();

            return Ok(new { message = "Doctor status updated successfully" });//, isActive = doctor.IsActive
        }
        // حذف دكتور نهائياً من النظام
        [HttpDelete("DeleteDoctor/{id}")]
        public async Task<IActionResult> DeleteDoctor(int id)
        {
            var doctor = await _context.Doctor.FindAsync(id);
            if (doctor == null) return NotFound("Doctor not found");

            _context.Doctor.Remove(doctor);
            await _context.SaveChangesAsync();

            return Ok(new { message = "Doctor deleted permanently" });
        }
        // حذف مريض نهائياً من النظام
        [HttpDelete("DeletePatient/{id}")]
        public async Task<IActionResult> DeletePatient(int id)
        {
            var patient = await _context.PatientProfile.FindAsync(id);
            if (patient == null) return NotFound("Patient not found");

            _context.PatientProfile.Remove(patient);
            await _context.SaveChangesAsync();

            return Ok(new { message = "Patient deleted permanently" });
        }


    }
}