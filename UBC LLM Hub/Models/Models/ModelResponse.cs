namespace UBC_LLM_Hub.Models.Models;

public class ModelResponse
{
    public string Response { get; set; } = string.Empty;
    public int TokensUsed { get; set; }
    public TimeSpan ProcessingTime { get; set; }
    public bool Success { get; set; }
    public string? ErrorMessage { get; set; }
}
