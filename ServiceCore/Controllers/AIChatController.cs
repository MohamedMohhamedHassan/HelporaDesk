using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ServiceCore.Helpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using ServiceCore.AiStudio;
using ServiceCore.Data;
using ServiceCore.Models;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace ServiceCore.Controllers
{
    [Authorize]
    public class AIChatController : Controller
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IConfiguration _configuration;
        private readonly ServiceCoreDbContext _db;
        private readonly IWebHostEnvironment _env;
        private readonly IAiOrchestratorService _orchestrator;

        private const string DefaultOllamaChatUrl = "https://ollama.com/api/chat";
        private const string DefaultOllamaChatModel = "gpt-oss:120b";
        private const string DefaultGenerateUrl = "https://ai.api.nvidia.com/v1/genai/black-forest-labs/flux.1-dev";
        private const string DefaultEditUrl = "https://ai.api.nvidia.com/v1/genai/black-forest-labs/flux.1-kontext-dev";

        public AIChatController(IHttpClientFactory httpClientFactory, IConfiguration configuration,
            ServiceCoreDbContext db, IWebHostEnvironment env, IAiOrchestratorService orchestrator)
        {
            _httpClientFactory = httpClientFactory;
            _configuration = configuration;
            _db = db;
            _env = env;
            _orchestrator = orchestrator;
        }

        // ─── Page ─────────────────────────────────────────────────────────────
        public IActionResult Index()
        {
            ViewData["Title"] = "AI Studio";
            return View();
        }

        // ─── Upload temporary image for Edit mode ──────────────────────────────
        [HttpPost]
        public async Task<IActionResult> UploadTempImage(IFormFile file)
        {
            if (file == null || file.Length == 0)
                return BadRequest(new { message = "No file provided." });

            var tempDir = Path.Combine(_env.WebRootPath, "ai-temp");
            Directory.CreateDirectory(tempDir);

            // Clean up old temp files (> 1 hour)
            foreach (var old in Directory.GetFiles(tempDir))
            {
                if (System.IO.File.GetCreationTimeUtc(old) < DateTime.UtcNow.AddHours(-1))
                    System.IO.File.Delete(old);
            }

            var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (!new[] { ".jpg", ".jpeg", ".png", ".webp" }.Contains(ext))
                ext = ".png";

            var fileName = $"{Guid.NewGuid()}{ext}";
            var filePath = Path.Combine(tempDir, fileName);
            await using var stream = System.IO.File.Create(filePath);
            await file.CopyToAsync(stream);

            var url = $"{Request.Scheme}://{Request.Host}/ai-temp/{fileName}";
            return Ok(new { url });
        }

        // ─── Master AI Orchestrator Endpoint ─────────────────────────────────
        [HttpPost]
        public async Task<IActionResult> Process([FromBody] ProcessOrchestratorRequest request)
        {
            if (string.IsNullOrWhiteSpace(request?.Prompt))
                return BadRequest(new { message = "Prompt is required" });

            try
            {
                var orchReq = new OrchestratorRequest
                {
                    UserPrompt = request.Prompt.Trim(),
                    InputImageBase64 = request.Image,
                    InputImageUrl = request.ImageUrl,
                    ChatHistory = request.Messages,
                    Height = request.Height > 0 ? request.Height : 1024,
                    Width = request.Width > 0 ? request.Width : 1024,
                    CfgScale = request.CfgScale > 0 ? request.CfgScale : 5.0,
                    Steps = request.Steps > 0 ? request.Steps : 30,
                    Seed = request.Seed,
                    MaxAttempts = 3
                };

                var result = await _orchestrator.ProcessRequestAsync(orchReq);
                if (!result.IsSuccess)
                {
                    return StatusCode(500, new { message = result.ErrorMessage ?? "Orchestration failed." });
                }

                return Ok(new
                {
                    intent = result.Intent,
                    model = result.TargetModel,
                    content = result.TextResponse,
                    imageDataUrl = result.GeneratedImageDataUrl,
                    finalPrompt = result.FinalPrompt,
                    attempts = result.AttemptsUsed,
                    reviewNotes = result.QualityReviewNotes
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = $"Internal server error: {ex.Message}" });
            }
        }

        [HttpPost]
        public async Task<IActionResult> Chat([FromBody] AiStudioChatRequest request)
        {
            if (string.IsNullOrWhiteSpace(request?.Prompt))
                return BadRequest(new { message = "Prompt is required" });

            var orchReq = new OrchestratorRequest
            {
                UserPrompt = request.Prompt.Trim(),
                ChatHistory = request.Messages,
                MaxAttempts = 3
            };

            var result = await _orchestrator.ProcessRequestAsync(orchReq);
            if (!result.IsSuccess)
            {
                return StatusCode(500, new { message = result.ErrorMessage ?? "Chat failed." });
            }

            return Json(new
            {
                message = new
                {
                    role = "assistant",
                    content = result.TextResponse ?? "No content returned."
                },
                intent = result.Intent,
                imageDataUrl = result.GeneratedImageDataUrl
            });
        }

        [HttpPost]
        public async Task<IActionResult> GenerateImage([FromBody] GenerateImageRequest request)
        {
            if (string.IsNullOrWhiteSpace(request?.Prompt))
                return BadRequest(new { message = "Prompt is required" });

            var sourceImage = !string.IsNullOrWhiteSpace(request.Image)
                ? request.Image.Trim()
                : request.ImageUrl?.Trim();

            var orchReq = new OrchestratorRequest
            {
                UserPrompt = request.Prompt.Trim(),
                InputImageBase64 = sourceImage,
                Height = request.Height > 0 ? request.Height : 1024,
                Width = request.Width > 0 ? request.Width : 1024,
                CfgScale = request.CfgScale > 0 ? request.CfgScale : 5.0,
                Steps = request.Steps > 0 ? request.Steps : 30,
                Seed = request.Seed,
                MaxAttempts = 3
            };

            var result = await _orchestrator.ProcessRequestAsync(orchReq);
            if (!result.IsSuccess || string.IsNullOrWhiteSpace(result.GeneratedImageDataUrl))
            {
                return StatusCode(500, new { message = result.ErrorMessage ?? "Image generation failed." });
            }

            return Json(new
            {
                data = new[]
                {
                    new
                    {
                        b64_json = result.GeneratedImageDataUrl,
                        image = result.GeneratedImageDataUrl
                    }
                },
                intent = result.Intent,
                targetModel = result.TargetModel,
                textResponse = result.TextResponse,
                attempts = result.AttemptsUsed
            });
        }

        // ─── Chat History (DB) ─────────────────────────────────────────────────
        private string CurrentUserId() =>
            User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue("sub")
            ?? User.Identity?.Name
            ?? "unknown";

        [HttpGet]
        public async Task<IActionResult> GetSessions()
        {
            var userId = CurrentUserId();
            var sessions = await _db.AiStudioSessions
                .Where(s => s.UserId == userId)
                .OrderByDescending(s => s.UpdatedAt)
                .Select(s => new
                {
                    s.Id,
                    s.Title,
                    s.Mode,
                    s.CreatedAt,
                    s.UpdatedAt,
                    MessageCount = s.Messages.Count
                })
                .ToListAsync();
            return Json(sessions);
        }

        [HttpGet]
        public async Task<IActionResult> GetSession(int id)
        {
            var userId = CurrentUserId();
            var session = await _db.AiStudioSessions
                .Include(s => s.Messages)
                .FirstOrDefaultAsync(s => s.Id == id && s.UserId == userId);
            if (session == null) return NotFound();
            return Json(new
            {
                session.Id, session.Title, session.Mode,
                session.CreatedAt, session.UpdatedAt,
                Messages = session.Messages.OrderBy(m => m.CreatedAt).Select(m => new
                {
                    m.Id, m.Role, m.Prompt, m.ImageDataUrl, m.InputImageUrl, m.Mode, m.CreatedAt
                })
            });
        }

        [HttpPost]
        public async Task<IActionResult> SaveMessage([FromBody] SaveMessageRequest req)
        {
            var userId = CurrentUserId();

            AiStudioSession? session;
            if (req.SessionId.HasValue)
            {
                session = await _db.AiStudioSessions
                    .FirstOrDefaultAsync(s => s.Id == req.SessionId && s.UserId == userId);
            }
            else
            {
                session = null;
            }

            if (session == null)
            {
                session = new AiStudioSession
                {
                    UserId = userId,
                    Title = req.Prompt.Length > 60 ? req.Prompt[..57] + "..." : req.Prompt,
                    Mode = req.Mode ?? "image",
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                };
                _db.AiStudioSessions.Add(session);
                await _db.SaveChangesAsync();
            }

            // Save user message
            _db.AiStudioMessages.Add(new AiStudioMessage
            {
                SessionId = session.Id,
                Role = "user",
                Prompt = req.Prompt,
                InputImageUrl = req.InputImageUrl,
                Mode = req.Mode ?? "image",
                CreatedAt = DateTime.UtcNow
            });

            // Save AI result message
            _db.AiStudioMessages.Add(new AiStudioMessage
            {
                SessionId = session.Id,
                Role = "ai",
                Prompt = req.Prompt,
                ImageDataUrl = req.ImageDataUrl,
                Mode = req.Mode ?? "image",
                CreatedAt = DateTime.UtcNow.AddMilliseconds(1)
            });

            session.UpdatedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync();

            return Ok(new { sessionId = session.Id });
        }

        [HttpPost]
        public async Task<IActionResult> DeleteSession(int id)
        {
            var userId = CurrentUserId();
            var session = await _db.AiStudioSessions
                .FirstOrDefaultAsync(s => s.Id == id && s.UserId == userId);
            if (session == null) return NotFound();
            _db.AiStudioSessions.Remove(session);
            await _db.SaveChangesAsync();
            return Ok();
        }
    }

    public class ProcessOrchestratorRequest
    {
        public string Prompt { get; set; } = string.Empty;
        public string? Image { get; set; }
        public string? ImageUrl { get; set; }
        public List<AiStudioChatMessageRequest>? Messages { get; set; }
        public int Height { get; set; }
        public int Width { get; set; }
        public double CfgScale { get; set; }
        public int Steps { get; set; }
        public int? Seed { get; set; }
    }

    public class GenerateImageRequest
    {
        public string Prompt { get; set; } = string.Empty;
        public string? Image { get; set; }
        public string? ImageUrl { get; set; }
        public string? Mode { get; set; }
        public int Height { get; set; }
        public int Width { get; set; }
        public double CfgScale { get; set; }
        public int Steps { get; set; }
        public int? Seed { get; set; }
    }

    public class AiStudioChatRequest
    {
        public string Prompt { get; set; } = string.Empty;
        public List<AiStudioChatMessageRequest>? Messages { get; set; }
    }

    public class AiStudioChatMessageRequest
    {
        public string Role { get; set; } = "user";
        public string Content { get; set; } = string.Empty;
    }

    public class SaveMessageRequest
    {
        public int? SessionId { get; set; }
        public string Prompt { get; set; } = string.Empty;
        public string? ImageDataUrl { get; set; }
        public string? InputImageUrl { get; set; }
        public string? Mode { get; set; }
    }
}
