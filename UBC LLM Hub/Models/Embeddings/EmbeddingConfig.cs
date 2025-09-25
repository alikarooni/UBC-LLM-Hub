namespace UBC_LLM_Hub.Models.Embeddings
{
    public class EmbeddingConfig
    {
        public string ModelName { get; set; } = string.Empty;
        public string ModelId { get; set; } = string.Empty;
        public string Provider { get; set; } = string.Empty;
        public string Type { get; set; } = string.Empty;
        public string Region { get; set; } = string.Empty;
        public bool Availability { get; set; }
        public string Description { get; set; } = string.Empty;
        public int Dimensions { get; set; }
        public int MaxInputTokens { get; set; }
    }
}
