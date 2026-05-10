namespace safespace.DTOs
{
    public class MoodDto
    {
        public List<string> Mood { get; set; }
    }
    public class DetectionDto
    {
        public List<string> Mood { get; set; }
        public List<string> Analyze { get; set; }
        //public string Analyze { get; set; } = string.Empty;
    }
    public class GeminiResponseDto
    {
        public Candidate[] candidates { get; set; }
    }

    public class Candidate
    {
        public Content content { get; set; }
    }

    public class Content
    {
        public Part[] parts { get; set; }
    }

    public class Part
    {
        public string text { get; set; }
    }
}
