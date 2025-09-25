using Amazon.BedrockRuntime;
using Amazon.BedrockRuntime.Model;
using System.Diagnostics;
using System.Text.Json;
using UBC_LLM_Hub.Models.Embeddings;

namespace UBC_LLM_Hub.Services
{
    public class EmbeddingService : IEmbeddingService
    {
        private readonly IConfiguration _configuration;
        private readonly ILogger<EmbeddingService> _logger;
        private readonly Dictionary<string, EmbeddingConfig> _embeddingModels;
        private readonly Dictionary<string, IAmazonBedrockRuntime> _bedrockClients;

        public EmbeddingService(IConfiguration configuration, ILogger<EmbeddingService> logger)
        {
            _configuration = configuration;
            _logger = logger;
            _embeddingModels = new Dictionary<string, EmbeddingConfig>();
            _bedrockClients = new Dictionary<string, IAmazonBedrockRuntime>();
            
            LoadEmbeddingModelsFromConfiguration();
            InitializeBedrockClients();
        }

        private void LoadEmbeddingModelsFromConfiguration()
        {
            var embeddingsSection = _configuration.GetSection("Embeddings");
            foreach (var modelSection in embeddingsSection.GetChildren())
            {
                var modelConfig = new EmbeddingConfig
                {
                    ModelName = modelSection["ModelName"] ?? "",
                    ModelId = modelSection["ModelId"] ?? "",
                    Provider = modelSection["Provider"] ?? "",
                    Region = modelSection["Region"] ?? "",
                    Availability = bool.Parse(modelSection["Availability"] ?? "false"),
                    Description = modelSection["Description"] ?? "",
                    Dimensions = int.Parse(modelSection["Dimensions"] ?? "0"),
                    MaxInputTokens = int.Parse(modelSection["MaxInputTokens"] ?? "0"),
                };

                _embeddingModels[modelConfig.ModelName] = modelConfig;
                _logger.LogInformation("Loaded embedding model: {ModelName}", modelConfig.ModelName);
            }
        }

        private void InitializeBedrockClients()
        {
            var uniqueRegions = _embeddingModels.Values
                .Select(m => m.Region)
                .Distinct()
                .ToList();

            foreach (var region in uniqueRegions)
            {
                try
                {
                    var regionEndpoint = Amazon.RegionEndpoint.GetBySystemName(region);
                    var config = new AmazonBedrockRuntimeConfig
                    {
                        RegionEndpoint = regionEndpoint
                    };
                    
                    var client = new AmazonBedrockRuntimeClient(config);
                    _bedrockClients[region] = client;
                    _logger.LogInformation("Initialized Bedrock client for region: {Region}", region);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to initialize Bedrock client for region: {Region}", region);
                }
            }
        }

        private IAmazonBedrockRuntime GetBedrockClientForRegion(string region)
        {
            if (_bedrockClients.TryGetValue(region, out var client))
            {
                return client;
            }

            // Fallback: create a new client for the region
            try
            {
                var regionEndpoint = Amazon.RegionEndpoint.GetBySystemName(region);
                var config = new AmazonBedrockRuntimeConfig
                {
                    RegionEndpoint = regionEndpoint
                };
                
                var newClient = new AmazonBedrockRuntimeClient(config);
                _bedrockClients[region] = newClient;
                return newClient;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to create Bedrock client for region: {Region}", region);
                throw;
            }
        }

        public async Task<EmbeddingResponse> GetEmbeddingsAsync(EmbeddingRequest request)
        {
            var stopwatch = Stopwatch.StartNew();
            try
            {
                // Use the first available embedding model if no specific model is requested
                var embeddingModel = _embeddingModels.Values.FirstOrDefault(m => m.ModelName == request.Model);
                if(embeddingModel == null)
                {
                    return new EmbeddingResponse
                    {
                        Success = false,
                        ErrorMessage = $"Embedding model '{request.Model}' not found",
                        ProcessingTime = stopwatch.Elapsed
                    };
                }

                if (!embeddingModel.Availability)
                {
                    return new EmbeddingResponse
                    {
                        Success = false,
                        ErrorMessage = $"Embedding model '{request.Model}' is currently unavailable",
                        ProcessingTime = stopwatch.Elapsed
                    };
                }

                var embeddingRequest = new InvokeModelRequest
                {
                    ModelId = embeddingModel.ModelId,
                    ContentType = "application/json",
                    Accept = "application/json",
                    Body = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(JsonSerializer.Serialize(new
                    {
                        inputText = request.Text
                    })))
                };

                var bedrockClient = GetBedrockClientForRegion(embeddingModel.Region);
                var response = await bedrockClient.InvokeModelAsync(embeddingRequest);
                var responseBody = JsonSerializer.Deserialize<JsonElement>(response.Body);
                
                stopwatch.Stop();

                var embedding = responseBody.GetProperty("embedding").EnumerateArray()
                    .Select(x => x.GetSingle())
                    .ToList();

                return new EmbeddingResponse
                {
                    Embedding = embedding,
                    ProcessingTime = stopwatch.Elapsed,
                    Success = true
                };
            }
            catch (Exception ex)
            {
                stopwatch.Stop();
                _logger.LogError(ex, "Error getting embeddings");
                return new EmbeddingResponse
                {
                    Success = false,
                    ErrorMessage = ex.Message,
                    ProcessingTime = stopwatch.Elapsed
                };
            }
        }

        public async Task<List<EmbeddingModelInfo>> GetAllEmbeddingModelsAsync()
        {
            return await Task.FromResult(_embeddingModels.Values
                .Where(m => m.Availability)
                .Select(m => new EmbeddingModelInfo
                {
                    ModelName = m.ModelName,                    
                    Provider = m.Provider,
                    Region = m.Region,
                    Description = m.Description,
                    Dimensions = m.Dimensions,
                    MaxInputTokens = m.MaxInputTokens,
                })
                .ToList());
        }

        public async Task<EmbeddingModelInfo?> GetEmbeddingModelInfoAsync(string modelName)
        {
            if (_embeddingModels.TryGetValue(modelName, out var modelConfig))
            {
                return await Task.FromResult(new EmbeddingModelInfo
                {
                    ModelName = modelConfig.ModelName,
                    Provider = modelConfig.Provider,
                    Region = modelConfig.Region,
                    Description = modelConfig.Description,
                    Dimensions = modelConfig.Dimensions,
                    MaxInputTokens = modelConfig.MaxInputTokens,
                });
            }

            return null;
        }
    }
}
