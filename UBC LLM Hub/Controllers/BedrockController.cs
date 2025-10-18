using Microsoft.AspNetCore.Mvc;
using UBC_LLM_Hub.Models.Embeddings;
using UBC_LLM_Hub.Models.Models;
using UBC_LLM_Hub.Services;

namespace UBC_LLM_Hub.Controllers
{
    [ApiController]
    [Route("api/")]
    public class BedrockController : ControllerBase
    {
        private readonly ILLMService _llmService;
        private readonly IEmbeddingService _embeddingService;
        private readonly ILogger<BedrockController> _logger;

        public BedrockController(ILLMService llmService, IEmbeddingService embeddingService, ILogger<BedrockController> logger)
        {
            _llmService = llmService;
            _embeddingService = embeddingService;
            _logger = logger;
        }

        /// <summary>
        /// Invoke any available model with a unified request
        /// </summary>
        /// <param name="request">The chat request with model name and parameters</param>
        /// <returns>Chat response from the specified model</returns>
        [HttpPost("chat")]
        public async Task<ActionResult<ModelResponse>> InvokeModel([FromBody] ModelRequest request)
        {
            try
            {
                if (string.IsNullOrEmpty(request.Model))
                {
                    return BadRequest(new ModelResponse
                    {
                        Success = false,
                        ErrorMessage = "ModelName is required"
                    });
                }

                var response = await _llmService.InvokeModelAsync(request);
                
                if (!response.Success)
                {
                    return BadRequest(response);
                }

                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in chat endpoint for model {ModelName}", request.Model);
                return StatusCode(500, new ModelResponse
                {
                    Success = false,
                    ErrorMessage = "Internal server error"
                });
            }
        }

        /// <summary>
        /// Get all available models and their configurations
        /// </summary>
        /// <returns>List of all available models</returns>
        [HttpGet("models")]
        public async Task<ActionResult<List<ModelInfo>>> GetAllModels()
        {
            try
            {
                var models = await _llmService.GetAllModelsAsync();
                return Ok(models);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting all models");
                return StatusCode(500, "Internal server error");
            }
        }

        /// <summary>
        /// Get information about a specific model
        /// </summary>
        /// <param name="modelName">The name of the model</param>
        /// <returns>Model information</returns>
        [HttpGet("models/{modelName}")]
        public async Task<ActionResult<ModelInfo>> GetModelInfo(string modelName)
        {
            try
            {
                var modelInfo = await _llmService.GetModelInfoAsync(modelName);
                
                if (modelInfo == null)
                {
                    return NotFound($"Model '{modelName}' not found");
                }

                return Ok(modelInfo);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting model info for {ModelName}", modelName);
                return StatusCode(500, "Internal server error");
            }
        }

        /// <summary>
        /// Get text embeddings
        /// </summary>
        /// <param name="request">The embedding request</param>
        /// <returns>Text embeddings</returns>
        [HttpPost("embeddings")]
        public async Task<ActionResult<EmbeddingResponse>> GetEmbeddings([FromBody] EmbeddingRequest request)
        {
            try
            {
                var response = await _embeddingService.GetEmbeddingsAsync(request);
                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in embeddings endpoint");
                return StatusCode(500, new EmbeddingResponse
                {
                    Success = false,
                    ErrorMessage = "Internal server error"
                });
            }
        }

        /// <summary>
        /// Get all available embedding models
        /// </summary>
        /// <returns>List of all available embedding models</returns>
        [HttpGet("embeddings/models")]
        public async Task<ActionResult<List<EmbeddingModelInfo>>> GetAllEmbeddingModels()
        {
            try
            {
                var models = await _embeddingService.GetAllEmbeddingModelsAsync();
                return Ok(models);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting all embedding models");
                return StatusCode(500, "Internal server error");
            }
        }

        /// <summary>
        /// Get information about a specific embedding model
        /// </summary>
        /// <param name="modelName">The name of the embedding model</param>
        /// <returns>Embedding model information</returns>
        [HttpGet("embeddings/models/{modelName}")]
        public async Task<ActionResult<EmbeddingModelInfo>> GetEmbeddingModelInfo(string modelName)
        {
            try
            {
                var modelInfo = await _embeddingService.GetEmbeddingModelInfoAsync(modelName);
                
                if (modelInfo == null)
                {
                    return NotFound($"Embedding model '{modelName}' not found");
                }

                return Ok(modelInfo);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting embedding model info for {ModelName}", modelName);
                return StatusCode(500, "Internal server error");
            }
        }

        /// <summary>
        /// Health check endpoint to verify application is alive
        /// </summary>
        /// <returns>Application status</returns>
        [HttpGet("health")]
        public ActionResult<object> HealthCheck()
        {
            try
            {
                return Ok(new
                {
                    status = "alive",
                    timestamp = DateTime.UtcNow,
                    application = "UBC LLM Hub",
                    environment = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? "Unknown"
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in health check endpoint");
                return StatusCode(500, new
                {
                    status = "error",
                    timestamp = DateTime.UtcNow,
                    error = "Internal server error"
                });
            }
        }
    }
}
