namespace UBC_LLM_Hub.Models.Embeddings
{
    public class EmbeddingModelInfo
    {
        public string ModelName { get; set; } = string.Empty;
        public string Provider { get; set; } = string.Empty;
        public string Region { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public int Dimensions { get; set; }
        public int MaxInputTokens { get; set; }
    }
}
