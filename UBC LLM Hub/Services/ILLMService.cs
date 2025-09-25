using UBC_LLM_Hub.Models.Models;

namespace UBC_LLM_Hub.Services
{
    public interface ILLMService
    {
        Task<ModelResponse> InvokeModelAsync(ModelRequest request);
        Task<List<ModelInfo>> GetAllModelsAsync();
        Task<ModelInfo?> GetModelInfoAsync(string modelName);
    }
}
