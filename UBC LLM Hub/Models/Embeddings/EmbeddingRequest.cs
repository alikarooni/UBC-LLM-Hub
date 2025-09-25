namespace UBC_LLM_Hub.Models.Embeddings
{
    public class EmbeddingRequest
    {
        public string Text { get; set; } = string.Empty;
        public string Model { get; set; } = string.Empty;
    }
}
