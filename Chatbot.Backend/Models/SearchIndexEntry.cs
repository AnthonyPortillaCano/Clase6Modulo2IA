namespace Chatbot.Backend.Models
{
    public class SearchIndexEntry
    {
        public string Id { get; set; } = string.Empty;
        public string Text { get; set; } = string.Empty;
        public float[] Embedding { get; set; } = Array.Empty<float>();
        public string Source { get; set; } = string.Empty;
    }
}
