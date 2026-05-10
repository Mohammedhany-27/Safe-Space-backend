using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
namespace safespace.Model
{
    public class DoctorProfile
    {
        public int Id { get; set; }
        //public int UserId { get; set; }
        //public User User { get; set; } 
        public string FullName { get; set; }=string.Empty;
        public string Gender { get; set; } = string.Empty;
        [Required]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required]
        public string PasswordHash { get; set; } = string.Empty;
        public string Position { get; set; } = string.Empty;
        public string Specialization { get; set; } = string.Empty;
        public int YearOfExperience { get; set; } = 0;
        [Range(1,5)]
        public double Rating { get; set; } = 0.0;
        public int ReviewsCount { get; set; } = 0;
        public string AboutSession { get; set; } = string.Empty;
        public string About { get; set; } = string.Empty;
        public string TherapyApproach { get; set; } = string.Empty; 

        //public string Certifications { get; set; } = string.Empty;

        public string? ProfileImageUrl { get; set; }
        public ICollection<Certification> Certification { get; set; } = new List<Certification>();

        public ICollection<Review> Review { get; set; } =new List<Review>();
        public ICollection<AvailableSlots> AvailableSlots { get; set; } = new List<AvailableSlots>();
    }
}
