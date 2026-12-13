using System.Linq;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ServiceCore.Helpers;
using ServiceCore.Data;
using ServiceCore.Models;

namespace ServiceCore.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "Admin")]
    public class SettingsApiController : ControllerBase
    {
        private readonly ServiceCoreDbContext _db;

        public SettingsApiController(ServiceCoreDbContext db)
        {
            _db = db;
        }

        [HttpGet]
        public IActionResult GetAll() => Ok(_db.Settings.ToList());

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Save([FromBody] SaveSettingRequest request)
        {
            if (!ModelState.IsValid || string.IsNullOrWhiteSpace(request.Key))
                return ValidationProblem(ModelState);

            var existing = _db.Settings.FirstOrDefault(x => x.Key == request.Key);
            if (existing == null)
            {
                _db.Settings.Add(new Setting { Key = request.Key.Trim(), Value = request.Value ?? string.Empty });
            }
            else
            {
                existing.Value = request.Value ?? string.Empty;
                _db.Settings.Update(existing);
            }
            _db.SaveChanges();
            return Ok();
        }

        public sealed class SaveSettingRequest
        {
            [Required, StringLength(100)]
            public string Key { get; set; } = string.Empty;

            [StringLength(4000)]
            public string? Value { get; set; }
        }
    }
}
