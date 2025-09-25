namespace UBC_LLM_Hub.LlmModels.Models
{
    public class ModelInfo
    {
        public string ModelName { get; set; } = string.Empty;
        public string Provider { get; set; } = string.Empty;
        public string Region { get; set; } = string.Empty;
        public int MaxTokens { get; set; }
        public double Temperature { get; set; }
        public double TopP { get; set; }
        public List<string> StopSequences { get; set; } = new();
        public string Description { get; set; } = string.Empty;
    }
}
