using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ServiceCore.Helpers;
using Microsoft.EntityFrameworkCore;
using ServiceCore.Data;
using ServiceCore.Models;
using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text;
using System.Text.Json;

namespace ServiceCore.Controllers
{
    [Authorize]
    public class HelpController : Controller
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IConfiguration _configuration;
        private readonly ServiceCoreDbContext _db;
        private readonly IWebHostEnvironment _env;

        public HelpController(
            IHttpClientFactory httpClientFactory,
            IConfiguration configuration,
            ServiceCoreDbContext db,
            IWebHostEnvironment env)
        {
            _httpClientFactory = httpClientFactory;
            _configuration = configuration;
            _db = db;
            _env = env;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var userId = GetCurrentUserId();
            var conversations = await _db.HelpChatConversations
                .AsNoTracking()
                .Where(c => c.UserId == userId)
                .OrderByDescending(c => c.UpdatedAt)
                .Take(30)
                .ToListAsync();

            var activeConversation = conversations.FirstOrDefault();
            var messages = activeConversation == null
                ? new List<HelpChatMessage>()
                : await _db.HelpChatMessages
                    .AsNoTracking()
                    .Include(m => m.Attachments)
                    .Where(m => m.ConversationId == activeConversation.Id)
                    .OrderBy(m => m.CreatedAt)
                    .ToListAsync();

            ViewBag.Conversations = conversations;
            ViewBag.ActiveConversation = activeConversation;
            ViewBag.Messages = messages;
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Chat([FromBody] ChatRequest request)
        {
            if (string.IsNullOrWhiteSpace(request?.Message))
                return BadRequest(new { error = "Message is required." });

            var userId = GetCurrentUserId();
            var conversation = await GetOrCreateConversationAsync(userId, request.ConversationId);
            var cleanMessage = request.Message.Trim();
            var now = ServiceCore.Helpers.CairoTime.Now;

            if (conversation.Title == "New chat")
            {
                conversation.Title = cleanMessage.Length > 60 ? cleanMessage[..60] + "..." : cleanMessage;
            }

            var userMessage = new HelpChatMessage
            {
                ConversationId = conversation.Id,
                Role = "user",
                Content = cleanMessage,
                CreatedAt = now
            };
            _db.HelpChatMessages.Add(userMessage);
            conversation.UpdatedAt = now;
            await _db.SaveChangesAsync();

            var apiKey = _configuration["AI:ApiKey"];
            var baseUrl = _configuration["AI:BaseUrl"] ?? "https://api.openai.com/v1/";
            var model = _configuration["AI:Model"] ?? "gpt-4o-mini";

            if (string.IsNullOrWhiteSpace(apiKey) || apiKey.Contains("YOUR_API_KEY"))
            {
                var fallback = "AI is not configured. Please add your API key to appsettings.json under AI.ApiKey.";
                await SaveAssistantReplyAsync(conversation, fallback);
                return Ok(new { conversationId = conversation.Id, reply = fallback });
            }

            var messages = new List<object>
            {
                new
                {
                    role = "system",
                    content = @"You are HelporaAI, a helpful general-purpose assistant for Helpora Desk users.
You can help with general conversation, business questions, writing, analysis, planning, IT support, and technical troubleshooting.
When users upload images, inspect and analyze the visible content carefully.
When users upload files, use the provided file text or metadata in your answer. If a file type cannot be read directly, say what information you can infer from its metadata and ask for a supported copy if needed.
Be clear, practical, and professional. Use markdown for code blocks and structured answers when useful."
                }
            };

            var dbHistory = await _db.HelpChatMessages
                .AsNoTracking()
                .Where(m => m.ConversationId == conversation.Id && m.Id != userMessage.Id)
                .OrderByDescending(m => m.CreatedAt)
                .Take(10)
                .OrderBy(m => m.CreatedAt)
                .ToListAsync();

            foreach (var h in dbHistory)
            {
                messages.Add(new { role = h.Role, content = h.Content });
            }

            var userContent = await BuildUserContentAsync(conversation.Id, userId, cleanMessage);
            messages.Add(new { role = "user", content = userContent });

            var client = _httpClientFactory.CreateClient();
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);

            var body = new
            {
                model,
                messages,
                max_tokens = 1024,
                temperature = 0.3
            };

            try
            {
                var jsonBody = JsonSerializer.Serialize(body);
                var content = new StringContent(jsonBody, Encoding.UTF8, "application/json");
                var finalUrl = baseUrl.EndsWith("/") ? baseUrl + "chat/completions" : baseUrl + "/chat/completions";
                var response = await client.PostAsync(finalUrl, content);
                var responseStr = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                {
                    var errorMsg = $"API Error `{(int)response.StatusCode}`.";
                    try
                    {
                        using var errDoc = JsonDocument.Parse(responseStr);
                        if (errDoc.RootElement.TryGetProperty("error", out var errorEl) &&
                            errorEl.TryGetProperty("message", out var msgEl))
                        {
                            errorMsg += $" Details: **{msgEl.GetString()}**";
                        }
                    }
                    catch { }

                    await SaveAssistantReplyAsync(conversation, errorMsg);
                    return Ok(new { conversationId = conversation.Id, reply = errorMsg });
                }

                using var doc = JsonDocument.Parse(responseStr);
                var reply = doc.RootElement
                    .GetProperty("choices")[0]
                    .GetProperty("message")
                    .GetProperty("content")
                    .GetString() ?? "Sorry, I could not get a response.";

                await SaveAssistantReplyAsync(conversation, reply);
                return Ok(new { conversationId = conversation.Id, reply });
            }
            catch (Exception ex)
            {
                var error = $"Connection error: {ex.Message}";
                await SaveAssistantReplyAsync(conversation, error);
                return Ok(new { conversationId = conversation.Id, reply = error });
            }
        }

        [HttpPost]
        public async Task<IActionResult> NewConversation()
        {
            var userId = GetCurrentUserId();
            var conversation = new HelpChatConversation
            {
                UserId = userId,
                Title = "New chat",
                CreatedAt = ServiceCore.Helpers.CairoTime.Now,
                UpdatedAt = ServiceCore.Helpers.CairoTime.Now
            };

            _db.HelpChatConversations.Add(conversation);
            await _db.SaveChangesAsync();

            return Json(new { conversationId = conversation.Id, title = conversation.Title });
        }

        [HttpGet]
        public async Task<IActionResult> Conversation(int id)
        {
            var userId = GetCurrentUserId();
            var conversation = await _db.HelpChatConversations
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.Id == id && c.UserId == userId);

            if (conversation == null) return NotFound();

            var messages = await _db.HelpChatMessages
                .AsNoTracking()
                .Include(m => m.Attachments)
                .Where(m => m.ConversationId == id)
                .OrderBy(m => m.CreatedAt)
                .Select(m => new
                {
                    m.Id,
                    m.Role,
                    m.Content,
                    m.CreatedAt,
                    attachments = m.Attachments.Select(a => new
                    {
                        a.Id,
                        a.FileName,
                        a.FileSize,
                        a.ContentType,
                        url = Url.Action(nameof(DownloadAttachment), "Help", new { id = a.Id })
                    })
                })
                .ToListAsync();

            return Json(new { conversationId = conversation.Id, conversation.Title, messages });
        }

        [HttpPost]
        public async Task<IActionResult> DeleteConversation(int id)
        {
            var userId = GetCurrentUserId();
            var conversation = await _db.HelpChatConversations
                .Include(c => c.Messages)
                    .ThenInclude(m => m.Attachments)
                .FirstOrDefaultAsync(c => c.Id == id && c.UserId == userId);

            if (conversation == null) return NotFound(new { error = "Conversation not found." });

            var attachmentPaths = conversation.Messages
                .SelectMany(m => m.Attachments)
                .Select(GetAttachmentPhysicalPath)
                .Where(System.IO.File.Exists)
                .ToList();

            _db.HelpChatConversations.Remove(conversation);
            await _db.SaveChangesAsync();

            foreach (var path in attachmentPaths)
            {
                try { System.IO.File.Delete(path); }
                catch { }
            }

            var nextConversation = await _db.HelpChatConversations
                .AsNoTracking()
                .Where(c => c.UserId == userId)
                .OrderByDescending(c => c.UpdatedAt)
                .Select(c => new { c.Id, c.Title })
                .FirstOrDefaultAsync();

            return Json(new
            {
                deletedConversationId = id,
                nextConversationId = nextConversation?.Id,
                nextTitle = nextConversation?.Title
            });
        }

        [HttpPost]
        [RequestSizeLimit(25 * 1024 * 1024)]
        public async Task<IActionResult> UploadAttachment(int? conversationId, IFormFile file)
        {
            if (file == null || file.Length == 0)
                return BadRequest(new { error = "File is required." });

            const long maxFileSize = 25 * 1024 * 1024;
            if (file.Length > maxFileSize)
                return BadRequest(new { error = "Maximum file size is 25 MB." });

            var userId = GetCurrentUserId();
            var conversation = await GetOrCreateConversationAsync(userId, conversationId);
            var uploadRoot = Path.Combine(_env.WebRootPath, "uploads", "help-chat", userId.ToString(), conversation.Id.ToString());
            Directory.CreateDirectory(uploadRoot);

            var extension = Path.GetExtension(file.FileName);
            var storedFileName = $"{Guid.NewGuid():N}{extension}";
            var fullPath = Path.Combine(uploadRoot, storedFileName);

            await using (var stream = System.IO.File.Create(fullPath))
            {
                await file.CopyToAsync(stream);
            }

            var message = new HelpChatMessage
            {
                ConversationId = conversation.Id,
                Role = "user",
                Content = $"Uploaded file: {file.FileName}",
                CreatedAt = ServiceCore.Helpers.CairoTime.Now
            };
            _db.HelpChatMessages.Add(message);
            await _db.SaveChangesAsync();

            var attachment = new HelpChatAttachment
            {
                MessageId = message.Id,
                UserId = userId,
                FileName = Path.GetFileName(file.FileName),
                StoredFileName = storedFileName,
                FilePath = $"/uploads/help-chat/{userId}/{conversation.Id}/{storedFileName}",
                ContentType = string.IsNullOrWhiteSpace(file.ContentType) ? "application/octet-stream" : file.ContentType,
                FileSize = file.Length,
                UploadedAt = ServiceCore.Helpers.CairoTime.Now
            };

            _db.HelpChatAttachments.Add(attachment);
            if (conversation.Title == "New chat") conversation.Title = $"File: {attachment.FileName}";
            conversation.UpdatedAt = ServiceCore.Helpers.CairoTime.Now;
            await _db.SaveChangesAsync();

            return Json(new
            {
                conversationId = conversation.Id,
                message = new
                {
                    message.Id,
                    message.Role,
                    message.Content,
                    attachments = new[]
                    {
                        new
                        {
                            attachment.Id,
                            attachment.FileName,
                            attachment.FileSize,
                            attachment.ContentType,
                            url = Url.Action(nameof(DownloadAttachment), "Help", new { id = attachment.Id })
                        }
                    }
                }
            });
        }

        [HttpGet]
        public async Task<IActionResult> DownloadAttachment(int id)
        {
            var userId = GetCurrentUserId();
            var attachment = await _db.HelpChatAttachments
                .AsNoTracking()
                .FirstOrDefaultAsync(a => a.Id == id && a.UserId == userId);

            if (attachment == null) return NotFound();

            var physicalPath = Path.Combine(
                _env.WebRootPath,
                attachment.FilePath.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));

            if (!System.IO.File.Exists(physicalPath)) return NotFound();
            return PhysicalFile(physicalPath, attachment.ContentType, attachment.FileName);
        }

        private int GetCurrentUserId()
        {
            var userIdString = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            return int.TryParse(userIdString, out var userId) ? userId : 0;
        }

        private async Task<HelpChatConversation> GetOrCreateConversationAsync(int userId, int? conversationId)
        {
            HelpChatConversation? conversation = null;
            if (conversationId.HasValue)
            {
                conversation = await _db.HelpChatConversations
                    .FirstOrDefaultAsync(c => c.Id == conversationId.Value && c.UserId == userId);
            }

            if (conversation != null) return conversation;

            conversation = new HelpChatConversation
            {
                UserId = userId,
                Title = "New chat",
                CreatedAt = ServiceCore.Helpers.CairoTime.Now,
                UpdatedAt = ServiceCore.Helpers.CairoTime.Now
            };
            _db.HelpChatConversations.Add(conversation);
            await _db.SaveChangesAsync();
            return conversation;
        }

        private async Task SaveAssistantReplyAsync(HelpChatConversation conversation, string reply)
        {
            _db.HelpChatMessages.Add(new HelpChatMessage
            {
                ConversationId = conversation.Id,
                Role = "assistant",
                Content = reply,
                CreatedAt = ServiceCore.Helpers.CairoTime.Now
            });
            conversation.UpdatedAt = ServiceCore.Helpers.CairoTime.Now;
            await _db.SaveChangesAsync();
        }

        private async Task<object> BuildUserContentAsync(int conversationId, int userId, string userMessage)
        {
            var attachments = await _db.HelpChatAttachments
                .AsNoTracking()
                .Where(a => a.UserId == userId && a.Message != null && a.Message.ConversationId == conversationId)
                .OrderByDescending(a => a.UploadedAt)
                .Take(5)
                .ToListAsync();

            if (!attachments.Any())
            {
                return userMessage;
            }

            var fileNotes = new StringBuilder();
            var parts = new List<object>();
            fileNotes.AppendLine(userMessage);
            fileNotes.AppendLine();
            fileNotes.AppendLine("Recent uploaded files available for this question:");

            foreach (var attachment in attachments.OrderBy(a => a.UploadedAt))
            {
                fileNotes.AppendLine($"- {attachment.FileName} ({attachment.ContentType}, {FormatBytes(attachment.FileSize)})");

                var physicalPath = GetAttachmentPhysicalPath(attachment);
                if (IsImageAttachment(attachment) && System.IO.File.Exists(physicalPath))
                {
                    var imageBytes = await System.IO.File.ReadAllBytesAsync(physicalPath);
                    if (imageBytes.Length <= 10 * 1024 * 1024)
                    {
                        var dataUrl = $"data:{attachment.ContentType};base64,{Convert.ToBase64String(imageBytes)}";
                        parts.Add(new
                        {
                            type = "image_url",
                            image_url = new { url = dataUrl }
                        });
                    }
                    else
                    {
                        fileNotes.AppendLine($"  Image was too large to inline for vision analysis ({FormatBytes(imageBytes.Length)}).");
                    }
                }
                else if (IsTextLikeAttachment(attachment) && System.IO.File.Exists(physicalPath))
                {
                    var text = await ReadTextPreviewAsync(physicalPath);
                    if (!string.IsNullOrWhiteSpace(text))
                    {
                        fileNotes.AppendLine($"  Text preview from {attachment.FileName}:");
                        fileNotes.AppendLine("```");
                        fileNotes.AppendLine(text);
                        fileNotes.AppendLine("```");
                    }
                }
                else
                {
                    fileNotes.AppendLine("  This file type is available as metadata only unless converted to text or image.");
                }
            }

            parts.Insert(0, new { type = "text", text = fileNotes.ToString() });
            return parts;
        }

        private string GetAttachmentPhysicalPath(HelpChatAttachment attachment)
        {
            return Path.Combine(
                _env.WebRootPath,
                attachment.FilePath.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
        }

        private static bool IsImageAttachment(HelpChatAttachment attachment)
        {
            var contentType = attachment.ContentType?.ToLowerInvariant() ?? string.Empty;
            var extension = Path.GetExtension(attachment.FileName).ToLowerInvariant();
            return contentType.StartsWith("image/") ||
                   extension is ".png" or ".jpg" or ".jpeg" or ".gif" or ".webp" or ".bmp";
        }

        private static bool IsTextLikeAttachment(HelpChatAttachment attachment)
        {
            var contentType = attachment.ContentType?.ToLowerInvariant() ?? string.Empty;
            var extension = Path.GetExtension(attachment.FileName).ToLowerInvariant();
            if (contentType.StartsWith("text/")) return true;

            return extension is ".txt" or ".log" or ".csv" or ".tsv" or ".json" or ".xml" or ".html" or ".htm"
                or ".css" or ".js" or ".ts" or ".cs" or ".sql" or ".md" or ".yml" or ".yaml" or ".ini"
                or ".config" or ".ps1" or ".bat" or ".cmd" or ".py" or ".java" or ".cpp" or ".c" or ".h";
        }

        private static async Task<string> ReadTextPreviewAsync(string physicalPath)
        {
            const int maxChars = 12000;
            await using var stream = System.IO.File.OpenRead(physicalPath);
            using var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
            var buffer = new char[maxChars + 1];
            var read = await reader.ReadBlockAsync(buffer, 0, buffer.Length);
            var text = new string(buffer, 0, Math.Min(read, maxChars));
            if (read > maxChars) text += "\n[File truncated for chat context.]";
            return text;
        }

        private static string FormatBytes(long bytes)
        {
            string[] units = { "B", "KB", "MB", "GB" };
            double value = bytes;
            var unit = 0;
            while (value >= 1024 && unit < units.Length - 1)
            {
                value /= 1024;
                unit++;
            }
            return $"{value:0.#} {units[unit]}";
        }
    }

    public class ChatRequest
    {
        public int? ConversationId { get; set; }
        public string? Message { get; set; }
    }
}
