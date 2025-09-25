namespace UBC_LLM_Hub.LlmModels.Models
{
    public class ChatResponse
    {
        public string Response { get; set; } = string.Empty;
        public int TokensUsed { get; set; }
        public TimeSpan ProcessingTime { get; set; }
        public bool Success { get; set; }
        public string? ErrorMessage { get; set; }
    }
}
