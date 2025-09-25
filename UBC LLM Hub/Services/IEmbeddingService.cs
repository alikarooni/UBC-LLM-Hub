using UBC_LLM_Hub.Models.Embeddings;

namespace UBC_LLM_Hub.Services
{
    public interface IEmbeddingService
    {
        Task<EmbeddingResponse> GetEmbeddingsAsync(EmbeddingRequest request);
        Task<List<EmbeddingModelInfo>> GetAllEmbeddingModelsAsync();
        Task<EmbeddingModelInfo?> GetEmbeddingModelInfoAsync(string modelName);
    }
}
