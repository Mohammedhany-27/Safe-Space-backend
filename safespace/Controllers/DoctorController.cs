using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using safespace.Data;
using safespace.DTOs;
using safespace.Model;
using System.Security.Claims;

namespace SafeSpace.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class DoctorController : ControllerBase
    {
        //Dependence
        private readonly AppDbContext _context;

        //constructor
        public DoctorController(AppDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> GetAllDoctors([FromQuery] string? search, [FromQuery] bool topRated = false)
        {
            var query = _context.Doctor
                .Include(d => d.Review)
                .AsQueryable();

            if (!string.IsNullOrEmpty(search))
            { 
                query = query.Where(d => d.FullName.ToLower().Contains(search.ToLower())
                                        || d.Specialization.ToLower().Contains(search.ToLower()));
            }

            var doctorsList = await query.Select(d => new DoctorCardDTO
            {
                Id = d.Id,
                FullName = d.FullName,
                Position= d.Position,
                Specialization = d.Specialization,
                //TherapyApproach = d.TherapyApproach,
                YearOfExperience = d.YearOfExperience,
                ImageUrl = d.ProfileImageUrl != null
                           ? "/images/" + Path.GetFileName(d.ProfileImageUrl)
                           : "/images/default.jpg",
                Rating = d.Review.Any() ? Math.Round(d.Review.Average(r => r.ReviewValue), 1) : 0,
                ReviewsCount = d.Review.Count()
            }).ToListAsync();

            //  حوار الـ Top Doctors (يرتب بالأعلى تقييماً)
            if (topRated)
            {
                doctorsList = doctorsList
                    .OrderByDescending(d => d.Rating)
                    .ThenByDescending(d => d.ReviewsCount)
                    .Take(3) 
                    .ToList();
            }

            return Ok(doctorsList);
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetDoctorProfile(int id)
        {
            var doctor = await _context.Doctor
                .Include(d => d.Certification)
                .Include(d => d.Review)
                .FirstOrDefaultAsync(d => d.Id == id);

            if (doctor == null)
                return NotFound("Doctor not found");

            var doctorDto = new DoctorProfileDTO
            {
                FullName = doctor.FullName,
                Position = doctor.Position,
                Specialization = doctor.Specialization,
                YearOfExperience = doctor.YearOfExperience,
                Rating = doctor.Review.Any()
                    ? Math.Round(doctor.Review.Average(r => r.ReviewValue), 1)
                    : 0,
                ReviewsCount = doctor.Review.Count(),
                About = doctor.About,
                AboutSession = doctor.AboutSession,
                TherapyApproach = doctor.TherapyApproach,
                ImageUrl = doctor.ProfileImageUrl != null
                           ? "/images/" + Path.GetFileName(doctor.ProfileImageUrl)
                           : "/images/default.jpg",
                Certifications = doctor.Certification.Select(c => c.Title).ToList(),
                Review = doctor.Review
                .OrderByDescending(r => r.CreatedAt)
                .Select(r => new ReviewDTO
                {
                    ReviewValue = r.ReviewValue,
                    ReviewDescription = r.ReviewDescription,
                    FormattedDate = r.CreatedAt.ToString("MMM yyyy")
                }).ToList()
                };

            return Ok(doctorDto);
        }
        /*[HttpGet("{id}/reviews")]
        public async Task<IActionResult> GetDoctorReviews(int id)
        {
            var reviews = await _context.Review
                .Where(r => r.DoctorProfileId == id)
                .OrderByDescending(r => r.CreatedAt)
                .Select(r => new ReviewDTO
                {
                    ReviewValue = r.ReviewValue,
                    ReviewDescription = r.ReviewDescription,
                    FormattedDate = r.CreatedAt.ToString("MMM yyyy")
                }).ToListAsync();
            return Ok(reviews);
        }*/


        [HttpPost("{id}/reviews")]
        //[Authorize(Roles = "Patient")]
        public async Task<IActionResult> AddReview(int id, [FromBody] CreateReviewDTO dto)
        {
            var userIdClaim = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier);
            if (userIdClaim == null) return Unauthorized();
            var userId = int.Parse(userIdClaim.Value);

            var patient = await _context.PatientProfile.FirstOrDefaultAsync(p => p.Id == userId);
            if (patient == null) return BadRequest("Patient profile not found.");

            var doctor = await _context.Doctor.FindAsync(id);
            if (doctor == null) return NotFound();

            var newReview = new Review
            {
                DoctorId = id,
                PatientProfileId = patient.Id,
                ReviewValue = dto.ReviewValue,
                ReviewDescription = dto.ReviewDescribtion
            };

            _context.Review.Add(newReview);
            await _context.SaveChangesAsync();
            return Ok(new { message = "Review added anonymously" });
        }
    }
}

