namespace UBC_LLM_Hub.LlmModels.Models
{
    public class ChatRequest
    {
        public string Message { get; set; } = string.Empty;
        public string Model { get; set; } = string.Empty;
        public double? Temperature { get; set; }
        public int? MaxTokens { get; set; }
        public int? TopP { get; set; }
        public string? SystemPrompt { get; set; }
    }
}
