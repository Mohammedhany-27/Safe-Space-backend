namespace safespace.Model
{
    public class ChatBotResponses
    {
        public int Id {  get; set; }
        public string Intent {  get; set; }=string.Empty;
        public string Language { get; set; }=string.Empty;
        public string Type { get; set; } = string.Empty;
        public string Emotion { get; set; } = string.Empty;
        public string Response { get; set; }= string.Empty;
    }
}
