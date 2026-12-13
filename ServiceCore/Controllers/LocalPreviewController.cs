using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ServiceCore.Controllers
{
    [AllowAnonymous]
    public sealed class LocalPreviewController : Controller
    {
        private readonly IWebHostEnvironment _environment;

        public LocalPreviewController(IWebHostEnvironment environment)
        {
            _environment = environment;
        }

        public IActionResult Index()
        {
            if (!_environment.IsDevelopment())
                return NotFound();

            return View("~/Views/Home/Preview.cshtml");
        }
    }
}
