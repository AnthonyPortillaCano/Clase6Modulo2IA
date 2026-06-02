namespace Chatbot.Backend.Models
{
    public class SearchResultItem
    {
        public string Id { get; set; }=string.Empty;
        public string Text { get; set; } = string.Empty;
        public string Source { get; set; } = string.Empty;  
        public float Score { get; set; }  
    }
}
