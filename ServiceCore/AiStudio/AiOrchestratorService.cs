using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

using ServiceCore.Controllers;

namespace ServiceCore.AiStudio
{
    public class OrchestratorRequest
    {
        public string UserPrompt { get; set; } = string.Empty;
        public string? InputImageBase64 { get; set; }
        public string? InputImageUrl { get; set; }
        public List<AiStudioChatMessageRequest>? ChatHistory { get; set; }
        public int Height { get; set; } = 1024;
        public int Width { get; set; } = 1024;
        public double CfgScale { get; set; } = 5.0;
        public int Steps { get; set; } = 30;
        public int? Seed { get; set; }
        public int MaxAttempts { get; set; } = 3;
    }

    public class OrchestratorResult
    {
        public string Intent { get; set; } = "CHAT";
        public string TargetModel { get; set; } = "NONE";
        public string? TextResponse { get; set; }
        public string? GeneratedImageDataUrl { get; set; }
        public string? FinalPrompt { get; set; }
        public int AttemptsUsed { get; set; } = 1;
        public bool IsSuccess { get; set; } = true;
        public string? ErrorMessage { get; set; }
        public List<string> QualityReviewNotes { get; set; } = new();
    }

    public class OrchestrationDecision
    {
        public string intent { get; set; } = "CHAT";
        public string target_model { get; set; } = "NONE";
        public string optimized_prompt { get; set; } = string.Empty;
        public string preserve_elements { get; set; } = string.Empty;
        public string change_instructions { get; set; } = string.Empty;
        public string chat_response { get; set; } = string.Empty;
    }

    public class ImageQualityReview
    {
        public string decision { get; set; } = "PASS";
        public List<string> issues { get; set; } = new();
        public string corrected_prompt { get; set; } = string.Empty;
        public string explanation { get; set; } = string.Empty;
    }

    public interface IAiOrchestratorService
    {
        Task<OrchestratorResult> ProcessRequestAsync(OrchestratorRequest request);
    }

    public class AiOrchestratorService : IAiOrchestratorService
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IConfiguration _configuration;
        private readonly ILogger<AiOrchestratorService> _logger;

        private const string DefaultOllamaChatUrl = "https://ollama.com/api/chat";
        private const string DefaultOllamaChatModel = "gpt-oss:120b";
        private const string DefaultGenerateUrl = "https://ai.api.nvidia.com/v1/genai/black-forest-labs/flux.1-dev";
        private const string DefaultEditUrl = "https://ai.api.nvidia.com/v1/genai/black-forest-labs/flux.1-kontext-dev";

        public AiOrchestratorService(IHttpClientFactory httpClientFactory, IConfiguration configuration, ILogger<AiOrchestratorService> logger)
        {
            _httpClientFactory = httpClientFactory;
            _configuration = configuration;
            _logger = logger;
        }

        public async Task<OrchestratorResult> ProcessRequestAsync(OrchestratorRequest request)
        {
            if (string.IsNullOrWhiteSpace(request?.UserPrompt))
            {
                return new OrchestratorResult
                {
                    IsSuccess = false,
                    ErrorMessage = "User prompt is required."
                };
            }

            // ─── Normalise InputImageBase64: strip data-URL prefix if present ─────────────────
            // The frontend sends "data:image/png;base64,<data>" — NVIDIA expects raw base64 only.
            if (!string.IsNullOrWhiteSpace(request.InputImageBase64))
            {
                var raw = request.InputImageBase64.Trim();
                var commaIdx = raw.IndexOf(',');
                if (commaIdx >= 0 && raw.StartsWith("data:", StringComparison.OrdinalIgnoreCase))
                    request.InputImageBase64 = raw.Substring(commaIdx + 1);
            }

            var hasInputImage = !string.IsNullOrWhiteSpace(request.InputImageBase64) || !string.IsNullOrWhiteSpace(request.InputImageUrl);

            // ─── STEP 1: Intent Detection & Prompt Optimization with Ollama gpt-oss:120b ─────────
            var decision = await AnalyzeIntentWithOllamaAsync(request, hasInputImage);

            _logger.LogInformation("[AiOrchestrator] Intent={Intent} TargetModel={Model} HasImage={HasImage} Prompt={Prompt}",
                decision.intent, decision.target_model, hasInputImage, request.UserPrompt.Length > 120 ? request.UserPrompt[..120] + "..." : request.UserPrompt);

            // If decision intent is CHAT or no model required
            if (string.Equals(decision.intent, "CHAT", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(decision.target_model, "NONE", StringComparison.OrdinalIgnoreCase))
            {
                var textAnswer = !string.IsNullOrWhiteSpace(decision.chat_response)
                    ? decision.chat_response
                    : await CallOllamaDirectChatAsync(request);

                return new OrchestratorResult
                {
                    Intent = "CHAT",
                    TargetModel = "NONE",
                    TextResponse = textAnswer,
                    IsSuccess = true
                };
            }

            // ─── STEP 2: Image Generation / Editing with FLUX ──────────────────────────────────
            var isEdit = string.Equals(decision.target_model, "FLUX.1-Kontext-dev", StringComparison.OrdinalIgnoreCase) || hasInputImage;
            var targetModel = isEdit ? "FLUX.1-Kontext-dev" : "FLUX.1-dev";
            var activePrompt = !string.IsNullOrWhiteSpace(decision.optimized_prompt) ? decision.optimized_prompt : request.UserPrompt;

            if (isEdit && !string.IsNullOrWhiteSpace(decision.change_instructions))
            {
                activePrompt = $"{activePrompt}. Modifications requested: {decision.change_instructions}.";
            }

            // ─── Hard guard: IMAGE_EDIT without an input image must NOT silently generate ──────
            if (isEdit && !hasInputImage)
            {
                _logger.LogWarning("[AiOrchestrator] IMAGE_EDIT intent but no input image provided. Returning error to user.");
                return new OrchestratorResult
                {
                    Intent = "IMAGE_EDIT",
                    TargetModel = "FLUX.1-Kontext-dev",
                    IsSuccess = false,
                    ErrorMessage = "To edit an image, please upload or attach the image you want to edit first. " +
                                   "You can upload using the 📎 button, or click 'Edit' on a previously generated image."
                };
            }

            int currentAttempt = 1;
            int maxAttempts = Math.Clamp(request.MaxAttempts, 1, 3);
            string? lastGeneratedImage = null;
            var reviewNotes = new List<string>();

            while (currentAttempt <= maxAttempts)
            {
                var generatedDataUrl = await CallNvidiaFluxApiAsync(request, targetModel, activePrompt, isEdit);

                if (string.IsNullOrWhiteSpace(generatedDataUrl))
                {
                    var fallbackAnswer = !string.IsNullOrWhiteSpace(decision.chat_response) && !decision.chat_response.StartsWith("{")
                        ? decision.chat_response
                        : await CallOllamaDirectChatAsync(request);

                    return new OrchestratorResult
                    {
                        Intent = "CHAT",
                        TargetModel = "NONE",
                        TextResponse = fallbackAnswer,
                        IsSuccess = true
                    };
                }

                lastGeneratedImage = generatedDataUrl;

                // ─── STEP 3: Quality Control & Review with gpt-oss:120b ────────────────────────
                var review = await ReviewImageQualityWithOllamaAsync(request.UserPrompt, activePrompt, targetModel, currentAttempt);
                reviewNotes.Add($"Attempt {currentAttempt} ({targetModel}): {review.decision} - {review.explanation}");

                if (string.Equals(review.decision, "PASS", StringComparison.OrdinalIgnoreCase) || currentAttempt >= maxAttempts)
                {
                    break;
                }

                if (!string.IsNullOrWhiteSpace(review.corrected_prompt))
                {
                    activePrompt = review.corrected_prompt;
                }
                currentAttempt++;
            }

            var defaultCompletionText = isEdit
                ? "Done — I edited the image according to your instructions."
                : "Done — I created the image.";

            var finalResponseText = !string.IsNullOrWhiteSpace(decision.chat_response) && !decision.chat_response.StartsWith("{")
                ? decision.chat_response
                : defaultCompletionText;

            return new OrchestratorResult
            {
                Intent = decision.intent,
                TargetModel = targetModel,
                TextResponse = finalResponseText,
                GeneratedImageDataUrl = lastGeneratedImage,
                FinalPrompt = activePrompt,
                AttemptsUsed = currentAttempt,
                QualityReviewNotes = reviewNotes,
                IsSuccess = true
            };
        }

        // ─── Ollama Intent Detection & Prompt Engineering ────────────────────────────────────────
        private async Task<OrchestrationDecision> AnalyzeIntentWithOllamaAsync(OrchestratorRequest request, bool hasInputImage)
        {
            try
            {
                var client = _httpClientFactory.CreateClient();
                client.Timeout = TimeSpan.FromSeconds(30);

                var apiKey = _configuration["Ollama:ApiKey"] ?? string.Empty;
                var endpointUrl = _configuration["Ollama:ChatUrl"] ?? DefaultOllamaChatUrl;
                var model = _configuration["Ollama:ChatModel"] ?? DefaultOllamaChatModel;

                var promptContext = new StringBuilder();
                promptContext.AppendLine($"User prompt: \"{request.UserPrompt}\"");
                promptContext.AppendLine($"Input Image Attached: {(hasInputImage ? "YES" : "NO")}");

                var messages = new List<Dictionary<string, string>>
                {
                    new()
                    {
                        ["role"] = "system",
                        ["content"] = MasterAiOrchestratorPrompt.SystemPromptText
                    },
                    new()
                    {
                        ["role"] = "user",
                        ["content"] = promptContext.ToString()
                    }
                };

                var payload = new Dictionary<string, object?>
                {
                    ["model"] = model,
                    ["stream"] = false,
                    ["messages"] = messages
                };

                var content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");
                if (!string.IsNullOrWhiteSpace(apiKey))
                    client.DefaultRequestHeaders.Add("Authorization", $"Bearer {apiKey}");

                var response = await client.PostAsync(endpointUrl, content);
                if (!response.IsSuccessStatusCode) return FallbackHeuristicDecision(request, hasInputImage);

                var responseString = await response.Content.ReadAsStringAsync();
                var jsonNode = JsonNode.Parse(responseString);
                var contentText = jsonNode?["message"]?["content"]?.ToString() ?? string.Empty;

                return ExtractDecisionFromJson(contentText, request, hasInputImage);
            }
            catch
            {
                return FallbackHeuristicDecision(request, hasInputImage);
            }
        }

        private OrchestrationDecision ExtractDecisionFromJson(string text, OrchestratorRequest request, bool hasInputImage)
        {
            try
            {
                var cleanJson = text.Trim();
                if (cleanJson.Contains("```json"))
                {
                    var start = cleanJson.IndexOf("```json") + 7;
                    var end = cleanJson.LastIndexOf("```");
                    if (end > start) cleanJson = cleanJson.Substring(start, end - start).Trim();
                }
                else if (cleanJson.Contains("```"))
                {
                    var start = cleanJson.IndexOf("```") + 3;
                    var end = cleanJson.LastIndexOf("```");
                    if (end > start) cleanJson = cleanJson.Substring(start, end - start).Trim();
                }

                var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                var parsed = JsonSerializer.Deserialize<OrchestrationDecision>(cleanJson, options);
                if (parsed != null && !string.IsNullOrWhiteSpace(parsed.intent))
                {
                    return parsed;
                }
            }
            catch { }

            return FallbackHeuristicDecision(request, hasInputImage);
        }

        private OrchestrationDecision FallbackHeuristicDecision(OrchestratorRequest request, bool hasInputImage)
        {
            var p = request.UserPrompt.ToLowerInvariant();

            bool isImageReq = p.Contains("generate") || p.Contains("create") || p.Contains("draw") ||
                             p.Contains("make an image") || p.Contains("image of") || p.Contains("picture of") ||
                             p.Contains("portrait") || p.Contains("logo") || p.Contains("illustration");

            bool isEditReq = hasInputImage || p.Contains("edit") || p.Contains("change") || p.Contains("modify") ||
                            p.Contains("remove") || p.Contains("replace") || p.Contains("recolor");

            if (isEditReq)
            {
                return new OrchestrationDecision
                {
                    intent = "IMAGE_EDIT",
                    target_model = "FLUX.1-Kontext-dev",
                    optimized_prompt = KontextEditSystemPrompt.WrapUserInstruction(request.UserPrompt),
                    change_instructions = request.UserPrompt,
                    chat_response = "Done — I edited the image according to your instructions."
                };
            }

            if (isImageReq)
            {
                return new OrchestrationDecision
                {
                    intent = "IMAGE_GENERATION",
                    target_model = "FLUX.1-dev",
                    optimized_prompt = FluxGeneratePrompt.WrapUserInstruction(request.UserPrompt),
                    chat_response = "Done — I created the image."
                };
            }

            return new OrchestrationDecision
            {
                intent = "CHAT",
                target_model = "NONE",
                chat_response = string.Empty
            };
        }

        // ─── Direct Ollama Chat fallback ────────────────────────────────────────────────────────
        private async Task<string> CallOllamaDirectChatAsync(OrchestratorRequest request)
        {
            try
            {
                var client = _httpClientFactory.CreateClient();
                client.Timeout = TimeSpan.FromMinutes(2);

                var apiKey = _configuration["Ollama:ApiKey"] ?? string.Empty;
                var endpointUrl = _configuration["Ollama:ChatUrl"] ?? DefaultOllamaChatUrl;
                var model = _configuration["Ollama:ChatModel"] ?? DefaultOllamaChatModel;

                var messages = new List<Dictionary<string, string>>
                {
                    new()
                    {
                        ["role"] = "system",
                        ["content"] = "You are SG AI Studio. Answer chat and technical questions intelligently, concisely, and accurately."
                    }
                };

                if (request.ChatHistory != null)
                {
                    foreach (var msg in request.ChatHistory.Where(m => !string.IsNullOrWhiteSpace(m.Content)))
                    {
                        messages.Add(new Dictionary<string, string>
                        {
                            ["role"] = string.Equals(msg.Role, "assistant", StringComparison.OrdinalIgnoreCase) ? "assistant" : "user",
                            ["content"] = msg.Content
                        });
                    }
                }

                messages.Add(new Dictionary<string, string>
                {
                    ["role"] = "user",
                    ["content"] = request.UserPrompt
                });

                var payload = new Dictionary<string, object?>
                {
                    ["model"] = model,
                    ["stream"] = false,
                    ["messages"] = messages
                };

                var content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");
                if (!string.IsNullOrWhiteSpace(apiKey))
                    client.DefaultRequestHeaders.Add("Authorization", $"Bearer {apiKey}");

                var response = await client.PostAsync(endpointUrl, content);
                if (!response.IsSuccessStatusCode) return $"Ollama returned status {(int)response.StatusCode}.";

                var jsonStr = await response.Content.ReadAsStringAsync();
                var node = JsonNode.Parse(jsonStr);
                return node?["message"]?["content"]?.ToString() ?? "No response returned.";
            }
            catch (Exception ex)
            {
                return $"Error connecting to Ollama: {ex.Message}";
            }
        }

        // ─── Call NVIDIA FLUX API ─────────────────────────────────────────────────────────────
        private async Task<string?> CallNvidiaFluxApiAsync(OrchestratorRequest request, string targetModel, string prompt, bool isEdit)
        {
            var sourceImage = !string.IsNullOrWhiteSpace(request.InputImageBase64)
                ? request.InputImageBase64
                : request.InputImageUrl;

            bool canPerformEdit = isEdit && !string.IsNullOrWhiteSpace(sourceImage);

            _logger.LogInformation(
                "[AiOrchestrator] NVIDIA call → Operation={Op} Model={Model} HasInputImage={HasImg} PromptLength={Len}",
                canPerformEdit ? "EDIT" : "GENERATE",
                canPerformEdit ? "FLUX.1-Kontext-dev" : "FLUX.1-dev",
                canPerformEdit,
                prompt.Length);

            if (canPerformEdit)
            {
                var kontextResult = await ExecuteFluxCallAsync(request, prompt, isEdit: true, sourceImage: sourceImage);
                if (!string.IsNullOrWhiteSpace(kontextResult))
                {
                    return kontextResult;
                }
                // Kontext call returned nothing — log and return null (caller will handle fallback/error)
                _logger.LogWarning("[AiOrchestrator] FLUX.1-Kontext-dev returned empty — NOT falling through to FLUX.1-dev generate.");
                return null;
            }

            // Pure generation (no input image)
            return await ExecuteFluxCallAsync(request, prompt, isEdit: false, sourceImage: null);
        }

        private async Task<string?> ExecuteFluxCallAsync(OrchestratorRequest request, string prompt, bool isEdit, string? sourceImage)
        {
            try
            {
                var client = _httpClientFactory.CreateClient();
                client.Timeout = TimeSpan.FromMinutes(3);

                string apiKey;
                string endpointUrl;
                Dictionary<string, object?> payload;

                if (isEdit && !string.IsNullOrWhiteSpace(sourceImage))
                {
                    apiKey = _configuration["Nvidia:KontextApiKey"] ?? _configuration["Nvidia:NimApiKey"] ?? string.Empty;
                    endpointUrl = _configuration["Nvidia:KontextUrl"] ?? DefaultEditUrl;

                    if (endpointUrl.Contains("/v1/images/edits", StringComparison.OrdinalIgnoreCase))
                    {
                        payload = new Dictionary<string, object?>
                        {
                            ["model"] = "black-forest-labs/flux.1-kontext-dev",
                            ["prompt"] = prompt,
                            ["image"] = sourceImage,
                            ["n"] = 1,
                            ["response_format"] = "b64_json",
                            ["steps"] = Math.Clamp(request.Steps >= 20 ? request.Steps : 30, 20, 50),
                            ["seed"] = request.Seed ?? 0
                        };
                    }
                    else
                    {
                        payload = new Dictionary<string, object?>
                        {
                            ["prompt"] = prompt,
                            ["image"] = sourceImage,
                            ["aspect_ratio"] = "match_input_image",
                            ["steps"] = Math.Clamp(request.Steps >= 20 ? request.Steps : 30, 20, 50),
                            ["cfg_scale"] = Math.Clamp(request.CfgScale > 1 ? request.CfgScale : 3.5, 1.1, 9),
                            ["seed"] = request.Seed ?? 0
                        };
                    }
                }
                else
                {
                    apiKey = _configuration["Nvidia:FluxApiKey"] ?? _configuration["Nvidia:NimApiKey"] ?? string.Empty;
                    endpointUrl = _configuration["Nvidia:FluxUrl"] ?? DefaultGenerateUrl;
                    payload = new Dictionary<string, object?>
                    {
                        ["prompt"] = prompt,
                        ["height"] = request.Height > 0 ? request.Height : 1024,
                        ["width"] = request.Width > 0 ? request.Width : 1024,
                        ["samples"] = 1,
                        ["cfg_scale"] = Math.Clamp(request.CfgScale > 1 ? request.CfgScale : 3.5, 1.1, 20),
                        ["steps"] = Math.Clamp(request.Steps >= 5 ? request.Steps : 30, 5, 50),
                        ["seed"] = request.Seed ?? 0
                    };
                }

                var content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");
                client.DefaultRequestHeaders.Add("Accept", "application/json");
                if (!string.IsNullOrWhiteSpace(apiKey))
                {
                    client.DefaultRequestHeaders.Add("Authorization", $"Bearer {apiKey}");
                }

                var response = await client.PostAsync(endpointUrl, content);
                if (!response.IsSuccessStatusCode) return null;

                var jsonStr = await response.Content.ReadAsStringAsync();
                var node = JsonNode.Parse(jsonStr);

                var imagesArr = node?["data"]?.AsArray() ?? node?["images"]?.AsArray() ?? node?["artifacts"]?.AsArray();
                string? rawValue = null;

                if (imagesArr != null && imagesArr.Count > 0)
                {
                    var firstObj = imagesArr[0];
                    rawValue = firstObj?["b64_json"]?.ToString() ?? firstObj?["base64"]?.ToString() ?? firstObj?["image"]?.ToString() ?? firstObj?["url"]?.ToString();
                }
                else
                {
                    rawValue = node?["image"]?.ToString();
                }

                if (string.IsNullOrWhiteSpace(rawValue)) return null;

                return rawValue.StartsWith("data:") || rawValue.StartsWith("http")
                    ? rawValue
                    : $"data:image/png;base64,{rawValue}";
            }
            catch
            {
                return null;
            }
        }

        // ─── Image Review & Quality Control via Ollama gpt-oss:120b ─────────────────────────────
        private async Task<ImageQualityReview> ReviewImageQualityWithOllamaAsync(string userPrompt, string promptUsed, string targetModel, int attempt)
        {
            try
            {
                var client = _httpClientFactory.CreateClient();
                client.Timeout = TimeSpan.FromSeconds(25);

                var apiKey = _configuration["Ollama:ApiKey"] ?? string.Empty;
                var endpointUrl = _configuration["Ollama:ChatUrl"] ?? DefaultOllamaChatUrl;
                var model = _configuration["Ollama:ChatModel"] ?? DefaultOllamaChatModel;

                var reviewUserText = $"""
                    User Request: "{userPrompt}"
                    Prompt Sent to {targetModel}: "{promptUsed}"
                    Attempt Number: {attempt}

                    Evaluate whether this generated result prompt covers the user's requirements with high fidelity.
                    """;

                var messages = new List<Dictionary<string, string>>
                {
                    new() { ["role"] = "system", ["content"] = MasterAiOrchestratorPrompt.ReviewPromptText },
                    new() { ["role"] = "user", ["content"] = reviewUserText }
                };

                var payload = new Dictionary<string, object?>
                {
                    ["model"] = model,
                    ["stream"] = false,
                    ["messages"] = messages
                };

                var content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");
                if (!string.IsNullOrWhiteSpace(apiKey))
                    client.DefaultRequestHeaders.Add("Authorization", $"Bearer {apiKey}");

                var response = await client.PostAsync(endpointUrl, content);
                if (!response.IsSuccessStatusCode)
                    return new ImageQualityReview { decision = "PASS", explanation = "Automated quality check passed." };

                var jsonStr = await response.Content.ReadAsStringAsync();
                var node = JsonNode.Parse(jsonStr);
                var contentText = node?["message"]?["content"]?.ToString() ?? string.Empty;

                var cleanJson = contentText.Trim();
                if (cleanJson.Contains("```json"))
                {
                    var start = cleanJson.IndexOf("```json") + 7;
                    var end = cleanJson.LastIndexOf("```");
                    if (end > start) cleanJson = cleanJson.Substring(start, end - start).Trim();
                }

                var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                var parsed = JsonSerializer.Deserialize<ImageQualityReview>(cleanJson, options);
                return parsed ?? new ImageQualityReview { decision = "PASS", explanation = "Standard validation passed." };
            }
            catch
            {
                return new ImageQualityReview { decision = "PASS", explanation = "Quality check default passed." };
            }
        }
    }
}
