using UBC_LLM_Hub.LlmModels.Models;

namespace UBC_LLM_Hub.Services
{
    public interface ILLMService
    {
        Task<ChatResponse> InvokeModelAsync(ChatRequest request);
        Task<List<ModelInfo>> GetAllModelsAsync();
        Task<ModelInfo?> GetModelInfoAsync(string modelName);
    }
}
