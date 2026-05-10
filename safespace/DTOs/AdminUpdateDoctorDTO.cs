namespace safespace.DTOs
{
    public class AdminUpdateDoctorDto
    {
        public string? FullName { get; set; }
        public string? Position { get; set; }
        public string? Specialization { get; set; }
        public int? YearOfExperience { get; set; }
        public string? About { get; set; }
        public string? AboutSession { get; set; }
        public string? TherapyApproach { get; set; }

        // السطر الجديد اللي هيستقبل لستة المواعيد من الداشبورد
        public List<SlotDto>? AvailableSlots { get; set; }
    }

    // 2. الكلاس الصغير بنحطه في "نفس الملف" تحت الكلاس الأولاني عادي جداً
    public class SlotDto
    {
        public DateTime date { get; set; }
        public string time { get; set; }

        //public SlotType Type { get; set; }
    }
}
