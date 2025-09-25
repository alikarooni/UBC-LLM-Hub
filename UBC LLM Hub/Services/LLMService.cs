using Amazon;
using Amazon.BedrockRuntime;
using Amazon.BedrockRuntime.Model;
using System.Diagnostics;
using System.Text.Json;
using UBC_LLM_Hub.Models.Models;

namespace UBC_LLM_Hub.Services
{
    public class LLMService : ILLMService
    {
        private readonly ILogger<LLMService> _logger;
        private readonly IConfiguration _configuration;
        private readonly Dictionary<string, ModelConfig> _models;
        private readonly Dictionary<string, IAmazonBedrockRuntime> _bedrockClients;

        public LLMService(ILogger<LLMService> logger, IConfiguration configuration)
        {
            _logger = logger;
            _configuration = configuration;
            _models = LoadModelsFromConfiguration();
            _bedrockClients = InitializeBedrockClients();
        }

        private Dictionary<string, ModelConfig> LoadModelsFromConfiguration()
        {
            var models = new Dictionary<string, ModelConfig>();
            var modelsSection = _configuration.GetSection("Models");
            
            foreach (var modelSection in modelsSection.GetChildren())
            {
                var modelConfig = new ModelConfig();
                modelSection.Bind(modelConfig);
                models[modelSection.Key] = modelConfig;
            }
            
            return models;
        }

        private Dictionary<string, IAmazonBedrockRuntime> InitializeBedrockClients()
        {
            var clients = new Dictionary<string, IAmazonBedrockRuntime>();
            var uniqueRegions = _models.Values.Select(m => m.Region).Distinct();

            foreach (var region in uniqueRegions)
            {
                try
                {
                    var regionEndpoint = RegionEndpoint.GetBySystemName(region);
                    var config = new AmazonBedrockRuntimeConfig
                    {
                        RegionEndpoint = regionEndpoint
                    };
                    
                    var client = new AmazonBedrockRuntimeClient(config);
                    clients[region] = client;
                    _logger.LogInformation("Initialized Bedrock client for region: {Region}", region);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to initialize Bedrock client for region: {Region}", region);
                }
            }

            return clients;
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
                var regionEndpoint = RegionEndpoint.GetBySystemName(region);
                var config = new AmazonBedrockRuntimeConfig
                {
                    RegionEndpoint = regionEndpoint
                };
                
                var newClient = new AmazonBedrockRuntimeClient(config);
                _bedrockClients[region] = newClient;
                _logger.LogInformation("Created new Bedrock client for region: {Region}", region);
                return newClient;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to create Bedrock client for region: {Region}", region);
                throw new InvalidOperationException($"Unable to create Bedrock client for region: {region}", ex);
            }
        }

        public async Task<ModelResponse> InvokeModelAsync(ModelRequest request)
        {
            var stopwatch = Stopwatch.StartNew();
            try
            {
                if (!_models.TryGetValue(request.Model, out var modelConfig))
                {
                    return new ModelResponse
                    {
                        Success = false,
                        ErrorMessage = $"Model '{request.Model}' not found",
                        ProcessingTime = stopwatch.Elapsed
                    };
                }

                // Check if model is available
                if (!modelConfig.Availability)
                {
                    return new ModelResponse
                    {
                        Success = false,
                        ErrorMessage = $"Model '{request.Model}' is currently unavailable",
                        ProcessingTime = stopwatch.Elapsed
                    };
                }

                var response = await InvokeModelWithConfig(request, modelConfig);
                stopwatch.Stop();
                
                response.ProcessingTime = stopwatch.Elapsed;
                return response;
            }
            catch (Exception ex)
            {
                stopwatch.Stop();
                _logger.LogError(ex, "Error invoking model {ModelName}", request.Model);
                return new ModelResponse
                {
                    Success = false,
                    ErrorMessage = ex.Message,
                    ProcessingTime = stopwatch.Elapsed
                };
            }
        }

        private async Task<ModelResponse> InvokeModelWithConfig(ModelRequest request, ModelConfig config)
        {
            var bedrockClient = GetBedrockClientForRegion(config.Region);
            
            var bedrockRequest = new InvokeModelRequest
            {
                ModelId = config.ModelId,
                ContentType = "application/json",
                Accept = "application/json",
                Body = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(CreateRequestBody(request, config)))
            };

            var response = await bedrockClient.InvokeModelAsync(bedrockRequest);
            var responseBody = JsonSerializer.Deserialize<JsonElement>(response.Body);
            
            return ParseResponse(responseBody, config);
        }

        private string CreateRequestBody(ModelRequest request, ModelConfig config)
        {
            var temperature = request.Temperature ?? config.Temperature;
            var maxTokens = request.MaxTokens ?? config.MaxTokens;
            var topP = request.TopP ?? config.TopP;
            var stopSequences = config.StopSequences;

            // Handle different model types
            if (config.ModelId.Contains("claude"))
            {
                return JsonSerializer.Serialize(new
                {
                    anthropic_version = "bedrock-2023-05-31",
                    max_tokens = maxTokens,
                    temperature = temperature,
                    top_p = topP,
                    stop_sequences = stopSequences,
                    messages = new[]
                    {
                        new
                        {
                            role = "user",
                            content = request.Message
                        }
                    }
                });
            }
            else if (config.ModelId.Contains("gpt-oss"))
            {
                return JsonSerializer.Serialize(new
                {
                    messages = new[]
                    {
                        new
                        {
                            role = "user",
                            content = request.Message
                        }
                    },
                    max_tokens = maxTokens,
                    temperature = temperature,
                    top_p = topP,
                    stop = stopSequences
                });
            }
            else if (config.ModelId.Contains("llama") || config.ModelId.Contains("mixtral"))
            {
                return JsonSerializer.Serialize(new
                {
                    prompt = request.Message,
                    max_gen_len = maxTokens,
                    temperature = temperature,
                    top_p = topP,
                    stop = stopSequences
                });
            }
            else if (config.ModelId.Contains("titan"))
            {
                return JsonSerializer.Serialize(new
                {
                    inputText = request.Message,
                    textGenerationConfig = new
                    {
                        maxTokenCount = maxTokens,
                        temperature = temperature,
                        topP = topP,
                        stopSequences = stopSequences
                    }
                });
            }
            else if (config.ModelId.Contains("command"))
            {
                return JsonSerializer.Serialize(new
                {
                    message = request.Message,
                    max_tokens = maxTokens,
                    temperature = temperature,
                    p = topP,
                    stop_sequences = stopSequences
                });
            }
            else if (config.ModelId.Contains("jamba"))
            {
                return JsonSerializer.Serialize(new
                {
                    prompt = request.Message,
                    maxTokens = maxTokens,
                    temperature = temperature,
                    topP = topP,
                    stopSequences = stopSequences
                });
            }
            else
            {
                // Default format
                return JsonSerializer.Serialize(new
                {
                    prompt = request.Message,
                    max_tokens = maxTokens,
                    temperature = temperature,
                    top_p = topP,
                    stop = stopSequences
                });
            }
        }

        private string RemoveReasoningTags(string response)
        {
            if (string.IsNullOrEmpty(response))
                return response;

            // Remove <reasoning>...</reasoning> tags and their content
            var reasoningPattern = @"<reasoning>.*?</reasoning>";
            var cleanedResponse = System.Text.RegularExpressions.Regex.Replace(response, reasoningPattern, "", System.Text.RegularExpressions.RegexOptions.Singleline | System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            
            // Clean up any extra whitespace
            return cleanedResponse.Trim();
        }

        private ModelResponse ParseResponse(JsonElement responseBody, ModelConfig config)
        {
            try
            {
                string responseText = "";
                int tokensUsed = 0;

                if (config.ModelId.Contains("claude"))
                {
                    responseText = responseBody.GetProperty("content")[0].GetProperty("text").GetString() ?? "";
                    if (responseBody.TryGetProperty("usage", out var usage))
                    {
                        tokensUsed = usage.GetProperty("input_tokens").GetInt32() + 
                                   usage.GetProperty("output_tokens").GetInt32();
                    }
                }
                else if (config.ModelId.Contains("gpt-oss"))
                {
                    responseText = responseBody.GetProperty("choices")[0].GetProperty("message").GetProperty("content").GetString() ?? "";
                    
                    // Remove reasoning tags and content for GPT-OSS models
                    responseText = RemoveReasoningTags(responseText);
                    
                    if (responseBody.TryGetProperty("usage", out var usage))
                    {
                        tokensUsed = usage.GetProperty("total_tokens").GetInt32();
                    }
                }
                else if (config.ModelId.Contains("llama") || config.ModelId.Contains("mixtral"))
                {
                    responseText = responseBody.GetProperty("generation").GetString() ?? "";
                }
                else if (config.ModelId.Contains("titan"))
                {
                    responseText = responseBody.GetProperty("results")[0].GetProperty("outputText").GetString() ?? "";
                    if (responseBody.TryGetProperty("results", out var results) && results.GetArrayLength() > 0)
                    {
                        if (results[0].TryGetProperty("tokenCount", out var tokenCount))
                        {
                            tokensUsed = tokenCount.GetInt32();
                        }
                    }
                }
                else if (config.ModelId.Contains("command"))
                {
                    responseText = responseBody.GetProperty("text").GetString() ?? "";
                }
                else if (config.ModelId.Contains("jamba"))
                {
                    responseText = responseBody.GetProperty("completions")[0].GetProperty("data").GetProperty("text").GetString() ?? "";
                }
                else
                {
                    // Try to find common response patterns
                    if (responseBody.TryGetProperty("generation", out var generation))
                        responseText = generation.GetString() ?? "";
                    else if (responseBody.TryGetProperty("text", out var text))
                        responseText = text.GetString() ?? "";
                    else if (responseBody.TryGetProperty("response", out var response))
                        responseText = response.GetString() ?? "";
                }

                return new ModelResponse
                {
                    Response = responseText,
                    TokensUsed = tokensUsed,
                    Success = true
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error parsing response for model {ModelId}", config.ModelId);
                return new ModelResponse
                {
                    Success = false,
                    ErrorMessage = "Failed to parse model response"
                };
            }
        }

        public async Task<List<ModelInfo>> GetAllModelsAsync()
        {
            return await Task.FromResult(_models
                .Where(kvp => kvp.Value.Availability) // Only return available models
                .Select(kvp => new ModelInfo
                {
                    ModelName = kvp.Value.ModelName,
                    Provider = kvp.Value.Provider,
                    Region = kvp.Value.Region,
                    Description = kvp.Value.Description,
                    MaxTokens = kvp.Value.MaxTokens,
                    Temperature = kvp.Value.Temperature,
                    TopP = kvp.Value.TopP,
                    StopSequences = kvp.Value.StopSequences
                    
                }).ToList());
        }

        public async Task<ModelInfo?> GetModelInfoAsync(string modelName)
        {
            if (!_models.TryGetValue(modelName, out var modelConfig))
            {
                return null;
            }

            return await Task.FromResult(new ModelInfo
            {
                ModelName = modelConfig.ModelName,
                Provider = modelConfig.Provider,
                Region = modelConfig.Region,
                Description = modelConfig.Description,
                MaxTokens = modelConfig.MaxTokens,
                Temperature = modelConfig.Temperature,
                TopP = modelConfig.TopP,
                StopSequences = modelConfig.StopSequences
            });
        }
    }
}
