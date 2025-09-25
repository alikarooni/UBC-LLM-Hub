namespace UBC_LLM_Hub.Models.Embeddings
{
    public class EmbeddingResponse
    {
        public List<float> Embedding { get; set; } = new();
        public TimeSpan ProcessingTime { get; set; }
        public bool Success { get; set; }
        public string? ErrorMessage { get; set; }
    }
}
