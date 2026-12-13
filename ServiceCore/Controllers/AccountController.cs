using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using ServiceCore.Helpers;
using ServiceCore.Data;
using ServiceCore.Models;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using System.DirectoryServices.AccountManagement;
using System.Security.Cryptography;
using System.Text;
using ServiceCore.Services;
using Microsoft.Extensions.Caching.Memory;

namespace ServiceCore.Controllers
{
    [Microsoft.AspNetCore.Authorization.Authorize]
    public class AccountController : Controller
    {
        private readonly ServiceCoreDbContext _db;
        private readonly IPasswordHasher<User> _passwordHasher;
        private readonly IConfiguration _configuration;
        private readonly IEmailService _emailService;
        private readonly Microsoft.Extensions.Caching.Memory.IMemoryCache _cache;

        public AccountController(
            ServiceCoreDbContext db,
            IPasswordHasher<User> passwordHasher,
            IConfiguration configuration,
            IEmailService emailService,
            Microsoft.Extensions.Caching.Memory.IMemoryCache cache)
        {
            _db = db;
            _passwordHasher = passwordHasher;
            _configuration = configuration;
            _emailService = emailService;
            _cache = cache;
        }

        [HttpGet]
        [Microsoft.AspNetCore.Authorization.Authorize(Roles = "Admin")]
        public IActionResult Register()
        {
            return View();
        }

        [HttpPost]
        [Microsoft.AspNetCore.Authorization.Authorize(Roles = "Admin")]
        public async Task<IActionResult> Register(string name, string email, string password, string confirmPassword)
        {
            if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            {
                ViewBag.Error = "All fields are required.";
                return View();
            }

            if (password != confirmPassword)
            {
                ViewBag.Error = "Passwords do not match.";
                return View();
            }

            if (password.Length < 12)
            {
                ViewBag.Error = "Password must be at least 12 characters.";
                return View();
            }

            // Check if email already exists
            if (_db.Users.Any(u => u.Email == email))
            {
                ViewBag.Error = "Email already registered.";
                return View();
            }

            var user = new ServiceCore.Models.User
            {
                Name = name,
                Email = email,
                Role = "User",
                IsActive = true
            };

            // Hash using ASP.NET Core Identity hasher
            user.PasswordHash = _passwordHasher.HashPassword(user, password);

            _db.Users.Add(user);
            await _db.SaveChangesAsync();

            ViewBag.Success = "Registration successful! Please login.";
            return RedirectToAction("Login");
        }

        [HttpGet("Account/Login")]
        [HttpGet("Account/SignIn")]
        [Microsoft.AspNetCore.Authorization.AllowAnonymous]
        public IActionResult Login(string? returnUrl = null)
        {
            // If already authenticated, redirect to home to prevent redirect loops
            if (User.Identity?.IsAuthenticated == true)
                return RedirectToAction("Index", "Home");
            ViewData["ReturnUrl"] = returnUrl;
            return View();
        }

        [HttpPost("Account/Login")]
        [HttpPost("Account/SignIn")]
        [Microsoft.AspNetCore.Authorization.AllowAnonymous]
        [Microsoft.AspNetCore.RateLimiting.EnableRateLimiting("login")]
        public async Task<IActionResult> Login(string email, string password, bool rememberMe = false, bool useAD = false, string? returnUrl = null)
        {

            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            {
                ViewBag.Error = "Email and password are required.";
                return View();
            }

            // Retrieve user by email or AdUsername
            var user = _db.Users.FirstOrDefault(u => u.Email == email || u.AdUsername == email);
            if (user != null && !user.IsActive)
            {
                ViewBag.Error = "Your account is locked. Please contact your admin.";
                return View();
            }

            bool isAuthenticated = false;

            // --- ACTIVE DIRECTORY AUTHENTICATION ---
            var adSettings = _configuration.GetSection("ActiveDirectory");
            bool adEnabled = adSettings.GetValue<bool>("Enabled");
            string? adDomain = adSettings.GetValue<string>("Domain");
            string? adServer = adSettings.GetValue<string>("Server");

            // Only attempt AD if user explicitly requested it via checkbox
            if (useAD && adEnabled && !string.IsNullOrEmpty(adDomain))
            {
                try
                {
                    using (PrincipalContext pc = !string.IsNullOrEmpty(adServer)
                        ? new PrincipalContext(ContextType.Domain, adDomain, adServer)
                        : new PrincipalContext(ContextType.Domain, adDomain))
                    {
                        // Try full email first, then just username
                        bool adAuthSuccess = pc.ValidateCredentials(email, password);
                        string username = email.Contains("@") ? email.Split('@')[0] : email;

                        if (!adAuthSuccess)
                        {
                            adAuthSuccess = pc.ValidateCredentials(username, password);
                        }

                        if (adAuthSuccess)
                        {
                            isAuthenticated = true;

                            // If user doesn't exist in our DB, create them from AD info
                            if (user == null)
                            {
                                user = _db.Users.FirstOrDefault(u => u.AdUsername == username);
                            }

                            if (user == null)
                            {
                                try {
                                    using (UserPrincipal up = UserPrincipal.FindByIdentity(pc, username))
                                    {
                                        if (up != null)
                                        {
                                            user = new User
                                            {
                                                Email = up.EmailAddress ?? email,
                                                Name = up.DisplayName ?? up.Name,
                                                AdUsername = username,
                                                Role = "User",
                                                IsActive = true
                                            };
                                        }
                                    }
                                } catch { /* Ignore lookup errors if auth succeeded */ }

                                // Fallback if up was null or lookup failed
                                if (user == null)
                                {
                                    user = new User { Email = email, Name = username, AdUsername = username, Role = "User", IsActive = true };
                                }

                                _db.Users.Add(user);
                                await _db.SaveChangesAsync();
                            }
                        }
                        else
                        {
                            ViewBag.Error = "Active Directory: Invalid credentials.";
                        }
                    }
                }
                catch (Exception ex)
                {
                    ViewBag.Error = $"AD Error: {ex.Message}";
                    System.Diagnostics.Debug.WriteLine($"AD Auth Error: {ex.Message}");
                }
            }

            // --- LOCAL DATABASE AUTHENTICATION (FALLBACK) ---
            if (!isAuthenticated)
            {
                if (user == null)
                {
                    ViewBag.Error = "Invalid email or password.";
                    return View();
                }

                // Verify using ASP.NET Core Identity hasher first
                var verifyResult = PasswordVerificationResult.Failed;
                if (!string.IsNullOrEmpty(user.PasswordHash))
                {
                    verifyResult = _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, password);
                }

                // Support legacy SHA256 hashed passwords (User.VerifyPassword) and re-hash
                if (verifyResult == PasswordVerificationResult.Failed)
                {
                    if (LegacyPasswordVerifier.Verify(password, user.PasswordHash))
                    {
                        user.PasswordHash = _passwordHasher.HashPassword(user, password);
                        _db.Users.Update(user);
                        await _db.SaveChangesAsync();
                        verifyResult = PasswordVerificationResult.Success;
                    }
                }

                if (verifyResult == PasswordVerificationResult.Success || verifyResult == PasswordVerificationResult.SuccessRehashNeeded)
                {
                    isAuthenticated = true;
                    if (verifyResult == PasswordVerificationResult.SuccessRehashNeeded)
                    {
                        user.PasswordHash = _passwordHasher.HashPassword(user, password);
                        _db.Users.Update(user);
                        await _db.SaveChangesAsync();
                    }
                }
            }

            if (!isAuthenticated || user == null)
            {
                if (user != null)
                {
                    try
                    {
                        _db.UserLoginAttempts.Add(new UserLoginAttempt
                        {
                            UserId = user.Id,
                            AttemptedAt = ServiceCore.Helpers.CairoTime.Now,
                            IsSuccessful = false,
                            IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString(),
                            UserAgent = Request.Headers.UserAgent.ToString()
                        });
                        await _db.SaveChangesAsync();

                        var fifteenMinsAgo = ServiceCore.Helpers.CairoTime.Now.AddMinutes(-15);
                        var recentFailures = await _db.UserLoginAttempts
                            .Where(a => a.UserId == user.Id && !a.IsSuccessful && a.AttemptedAt >= fifteenMinsAgo)
                            .CountAsync();

                        if (recentFailures >= 3)
                        {
                            user.IsActive = false;
                            _db.Users.Update(user);
                            await _db.SaveChangesAsync();
                            ViewBag.Error = "Your account has been locked due to 3 failed login attempts. Please contact your administrator.";
                            return View();
                        }
                        else
                        {
                            int remaining = 3 - recentFailures;
                            ViewBag.Error = $"Invalid email or password. Warning: {remaining} attempt{(remaining == 1 ? "" : "s")} remaining before account lock.";
                            return View();
                        }
                    }
                    catch (Exception ex)
                    {
                        // If the audit table is missing or the tracking query fails, continue with normal invalid login handling.
                        System.Diagnostics.Debug.WriteLine($"Login attempt tracking failure: {ex.Message}");
                    }
                }

                ViewBag.Error = "Invalid email or password.";
                return View();
            }

            try
            {
                if (_configuration.GetValue<bool>("Security:RequireEmailOtpMfa", false))
                {
                    await SendMfaOtpAsync(user, rememberMe, returnUrl);
                    return RedirectToAction(nameof(VerifyOtp));
                }

                // Update last login
                user.LastLoginAt = ServiceCore.Helpers.CairoTime.Now;
                _db.Users.Update(user);

                // --- AUDIT SYSTEM ---
                var logEntry = new ActivityLog
                {
                    Action = "Login",
                    Description = "User logged into the system.",
                    UserId = user.Id,
                    LocationId = user.LocationId,
                    CreatedAt = ServiceCore.Helpers.CairoTime.Now
                };
                _db.ActivityLogs.Add(logEntry);
                // --------------------

                await _db.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                // Non-fatal login activity logging failure should not prevent user authentication
                System.Diagnostics.Debug.WriteLine($"Login post-processing error: {ex.Message}");
            }

            // Ensure user has a valid SecurityStamp
            if (string.IsNullOrEmpty(user.SecurityStamp))
            {
                user.SecurityStamp = Guid.NewGuid().ToString("N");
            }
            user.LastLoginAt = ServiceCore.Helpers.CairoTime.Now;
            _db.Users.Update(user);
            await _db.SaveChangesAsync();

            // Refresh security stamp cache immediately
            _cache.Set($"User_SecurityStamp_{user.Id}", (user.SecurityStamp, user.IsActive), TimeSpan.FromSeconds(15));

            // Create claims
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Name, user.Name),
                new Claim(ClaimTypes.Email, user.Email),
                new Claim(ClaimTypes.Role, user.Role ?? "User"),
                new Claim("SecurityStamp", user.SecurityStamp)
            };

            var claimsIdentity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            var authProperties = new AuthenticationProperties
            {
                IsPersistent = true,
                ExpiresUtc = rememberMe ? DateTimeOffset.UtcNow.AddDays(30) : null
            };

            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                new ClaimsPrincipal(claimsIdentity),
                authProperties);

            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)
                && !returnUrl.Contains("/Account/Login") && !returnUrl.Contains("/Account/SignIn"))
            {
                return Redirect(returnUrl);
            }

            // Initialize Session/Cookie with User's Location or -1 (All Locations) for privileged roles
            if (ActiveLocationHelper.AllowedLocationSwitchRoles.Any(r => r.Equals(user.Role, StringComparison.OrdinalIgnoreCase)))
            {
                HttpContext.SetActiveLocationId(user.LocationId ?? -1);
            }

            return RedirectToAction("Index", "Home");
        }

        [HttpGet]
        [Microsoft.AspNetCore.Authorization.AllowAnonymous]
        public IActionResult VerifyOtp()
        {
            if (!HttpContext.Session.TryGetValue("PendingMfaUserId", out _))
            {
                return RedirectToAction(nameof(Login));
            }

            var lastSentTicksStr = HttpContext.Session.GetString("LastMfaOtpSentTicks");
            if (long.TryParse(lastSentTicksStr, out var lastSentTicks) && lastSentTicks > 0)
            {
                var secondsPassed = (DateTime.UtcNow.Ticks - lastSentTicks) / TimeSpan.TicksPerSecond;
                var secondsRemaining = 60 - secondsPassed;
                ViewBag.ResendCooldownSeconds = secondsRemaining > 0 ? (int)secondsRemaining : 0;
            }
            else
            {
                ViewBag.ResendCooldownSeconds = 0;
            }

            var resendCount = HttpContext.Session.GetInt32("MfaOtpResendCount") ?? 0;
            ViewBag.ResendAttemptsRemaining = Math.Max(0, 3 - resendCount);

            return View();
        }

        [HttpPost]
        [Microsoft.AspNetCore.Authorization.AllowAnonymous]
        [Microsoft.AspNetCore.RateLimiting.EnableRateLimiting("otp")]
        public async Task<IActionResult> VerifyOtp(string code)
        {
            var pendingUserId = HttpContext.Session.GetInt32("PendingMfaUserId");
            if (pendingUserId == null)
            {
                return RedirectToAction(nameof(Login));
            }

            var user = await _db.Users.FindAsync(pendingUserId.Value);
            if (user == null || !user.IsActive)
            {
                HttpContext.Session.Remove("PendingMfaUserId");
                return RedirectToAction(nameof(Login));
            }

            var now = ServiceCore.Helpers.CairoTime.Now;
            var otp = await _db.UserMfaOtps
                .Where(o => o.UserId == user.Id && o.UsedAt == null && o.ExpiresAt >= now)
                .OrderByDescending(o => o.Id)
                .FirstOrDefaultAsync();

            if (otp == null)
            {
                ViewBag.Error = "OTP expired. Please request a new code or login again.";
                return View();
            }

            if (otp.AttemptCount >= 5)
            {
                ViewBag.Error = "Maximum 5 attempts exceeded for this code. Please resend a new code.";
                return View();
            }

            if (!FixedTimeEquals(otp.CodeHash, HashOtp(code)))
            {
                otp.AttemptCount++;
                await _db.SaveChangesAsync();

                if (otp.AttemptCount >= 5)
                {
                    ViewBag.Error = "Maximum 5 attempts reached. This code is now invalid. Please resend a new code.";
                }
                else
                {
                    int remaining = 5 - otp.AttemptCount;
                    ViewBag.Error = $"Invalid OTP code. {remaining} attempt{(remaining == 1 ? "" : "s")} remaining.";
                }
                return View();
            }

            otp.UsedAt = now;
            _db.UserLoginAttempts.Add(new UserLoginAttempt
            {
                UserId = user.Id,
                AttemptedAt = now,
                IsSuccessful = true,
                IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString(),
                UserAgent = Request.Headers.UserAgent.ToString()
            });
            await _db.SaveChangesAsync();

            await SignInUserAsync(user, HttpContext.Session.GetString("PendingMfaRememberMe") == "true");

            var returnUrl = HttpContext.Session.GetString("PendingMfaReturnUrl");
            HttpContext.Session.Remove("PendingMfaUserId");
            HttpContext.Session.Remove("PendingMfaRememberMe");
            HttpContext.Session.Remove("PendingMfaReturnUrl");
            HttpContext.Session.Remove("LastMfaOtpSentTicks");
            HttpContext.Session.Remove("MfaOtpResendCount");

            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)
                && !returnUrl.Contains("/Account/Login") && !returnUrl.Contains("/Account/SignIn"))
            {
                return Redirect(returnUrl);
            }

            return RedirectToAction("Index", "Home");
        }

        [HttpPost]
        [Microsoft.AspNetCore.Authorization.AllowAnonymous]
        [Microsoft.AspNetCore.RateLimiting.EnableRateLimiting("otp")]
        public async Task<IActionResult> ResendOtp()
        {
            var pendingUserId = HttpContext.Session.GetInt32("PendingMfaUserId");
            if (pendingUserId == null)
            {
                return RedirectToAction(nameof(Login));
            }

            var user = await _db.Users.FindAsync(pendingUserId.Value);
            if (user == null || !user.IsActive)
            {
                HttpContext.Session.Remove("PendingMfaUserId");
                return RedirectToAction(nameof(Login));
            }

            var currentResendCount = HttpContext.Session.GetInt32("MfaOtpResendCount") ?? 0;
            if (currentResendCount >= 3)
            {
                ViewBag.Error = "Maximum 3 resend attempts exceeded. Please go back to login.";
                ViewBag.ResendAttemptsRemaining = 0;
                ViewBag.ResendCooldownSeconds = 0;
                return View(nameof(VerifyOtp));
            }

            var lastSentTicksStr = HttpContext.Session.GetString("LastMfaOtpSentTicks");
            if (long.TryParse(lastSentTicksStr, out var lastSentTicks) && lastSentTicks > 0)
            {
                var secondsPassed = (DateTime.UtcNow.Ticks - lastSentTicks) / TimeSpan.TicksPerSecond;
                if (secondsPassed < 60)
                {
                    ViewBag.ResendCooldownSeconds = (int)(60 - secondsPassed);
                    ViewBag.ResendAttemptsRemaining = 3 - currentResendCount;
                    ViewBag.Error = $"Please wait {60 - secondsPassed} seconds before requesting a new code.";
                    return View(nameof(VerifyOtp));
                }
            }

            var rememberMe = HttpContext.Session.GetString("PendingMfaRememberMe") == "true";
            var returnUrl = HttpContext.Session.GetString("PendingMfaReturnUrl");
            await SendMfaOtpAsync(user, rememberMe, returnUrl);

            currentResendCount++;
            HttpContext.Session.SetInt32("MfaOtpResendCount", currentResendCount);

            int remaining = 3 - currentResendCount;
            ViewBag.Message = $"A new verification code has been sent to your email. ({remaining} resend attempt{(remaining == 1 ? "" : "s")} remaining)";
            ViewBag.ResendCooldownSeconds = 60;
            ViewBag.ResendAttemptsRemaining = remaining;
            return View(nameof(VerifyOtp));
        }

        [HttpPost]
        public async Task<IActionResult> Logout()
        {
            var userIdString = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            if (int.TryParse(userIdString, out int userId))
            {
                var userRecord = await _db.Users.FindAsync(userId);
                if (userRecord != null)
                {
                    // Rotate security stamp: this immediately and permanently invalidates
                    // all existing cookies and sessions for this user across all browsers/machines.
                    userRecord.SecurityStamp = Guid.NewGuid().ToString("N");
                    _db.Users.Update(userRecord);

                    // Update memory cache immediately with new stamp so any replayed cookie is instantly rejected
                    _cache.Set($"User_SecurityStamp_{userId}", (userRecord.SecurityStamp, userRecord.IsActive), TimeSpan.FromSeconds(15));
                }

                var logEntry = new ActivityLog
                {
                    Action = "Logout",
                    Description = "User logged out of the system.",
                    UserId = userId,
                    LocationId = userRecord?.LocationId,
                    CreatedAt = ServiceCore.Helpers.CairoTime.Now
                };
                _db.ActivityLogs.Add(logEntry);
                await _db.SaveChangesAsync();
            }

            HttpContext.Session.Clear();

            // Delete all cookies explicitly
            foreach (var cookie in Request.Cookies.Keys)
            {
                Response.Cookies.Delete(cookie);
            }

            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction("Login");
        }

        private async Task SendMfaOtpAsync(User user, bool rememberMe, string? returnUrl)
        {
            var code = RandomNumberGenerator.GetInt32(100000, 1000000).ToString();
            var now = ServiceCore.Helpers.CairoTime.Now;
            var otpMinutes = Math.Clamp(_configuration.GetValue<int?>("Security:OtpMinutes") ?? 10, 3, 30);

            _db.UserMfaOtps.Add(new UserMfaOtp
            {
                UserId = user.Id,
                CodeHash = HashOtp(code),
                CreatedAt = now,
                ExpiresAt = now.AddMinutes(otpMinutes)
            });
            await _db.SaveChangesAsync();

            HttpContext.Session.SetInt32("PendingMfaUserId", user.Id);
            HttpContext.Session.SetString("PendingMfaRememberMe", rememberMe ? "true" : "false");
            HttpContext.Session.SetString("LastMfaOtpSentTicks", DateTime.UtcNow.Ticks.ToString());
            if (!string.IsNullOrWhiteSpace(returnUrl))
            {
                HttpContext.Session.SetString("PendingMfaReturnUrl", returnUrl);
            }

            await _emailService.SendEmailAsync(
                user.Email,
                "Helpora Desk login verification code",
                $"<p>Your Helpora Desk verification code is:</p><h2>{code}</h2><p>This code expires in {otpMinutes} minutes.</p>");
        }

        private async Task SignInUserAsync(User user, bool rememberMe)
        {
            if (string.IsNullOrEmpty(user.SecurityStamp))
            {
                user.SecurityStamp = Guid.NewGuid().ToString("N");
            }
            user.LastLoginAt = ServiceCore.Helpers.CairoTime.Now;
            _db.Users.Update(user);
            _db.ActivityLogs.Add(new ActivityLog
            {
                Action = "Login",
                Description = "User logged into the system.",
                UserId = user.Id,
                LocationId = user.LocationId,
                CreatedAt = ServiceCore.Helpers.CairoTime.Now
            });
            await _db.SaveChangesAsync();

            // Refresh security stamp cache immediately
            _cache.Set($"User_SecurityStamp_{user.Id}", (user.SecurityStamp, user.IsActive), TimeSpan.FromSeconds(15));

            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Name, user.Name),
                new Claim(ClaimTypes.Email, user.Email),
                new Claim(ClaimTypes.Role, user.Role ?? "User"),
                new Claim("SecurityStamp", user.SecurityStamp)
            };

            var claimsIdentity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            var authProperties = new AuthenticationProperties
            {
                IsPersistent = true,
                ExpiresUtc = rememberMe ? DateTimeOffset.UtcNow.AddDays(30) : null
            };

            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                new ClaimsPrincipal(claimsIdentity),
                authProperties);

            if (ActiveLocationHelper.AllowedLocationSwitchRoles.Any(r => r.Equals(user.Role, StringComparison.OrdinalIgnoreCase)))
            {
                HttpContext.SetActiveLocationId(user.LocationId ?? -1);
            }
        }

        private static string HashOtp(string code)
        {
            var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(code.Trim()));
            return Convert.ToHexString(bytes);
        }

        private static bool FixedTimeEquals(string left, string right)
        {
            var leftBytes = Encoding.UTF8.GetBytes(left);
            var rightBytes = Encoding.UTF8.GetBytes(right);
            return leftBytes.Length == rightBytes.Length && CryptographicOperations.FixedTimeEquals(leftBytes, rightBytes);
        }

        [HttpPost]
        [Microsoft.AspNetCore.Authorization.Authorize]
        public async Task<IActionResult> SetLocation(int locationId, string returnUrl)
        {
            // SECURITY: Role read from authenticated claims only via centralized helper
            if (!HttpContext.CanSwitchLocation())
                return Forbid();

            // Validate locationId exists in DB (prevent arbitrary ID injection)
            if (locationId != -1)
            {
                var locationExists = await _db.Locations.AnyAsync(l => l.Id == locationId);
                if (!locationExists)
                    return BadRequest("Invalid location.");
            }

            HttpContext.SetActiveLocationId(locationId);

            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                return Redirect(returnUrl);

            return RedirectToAction("Index", "Home");
        }

        [HttpGet]
        [Microsoft.AspNetCore.Authorization.AllowAnonymous]
        public IActionResult AccessDenied()
        {
            return View();
        }

        [HttpGet]
        [Microsoft.AspNetCore.Authorization.AllowAnonymous]
        public async Task<IActionResult> CompleteRegistration(string token)
        {
            if (string.IsNullOrEmpty(token))
            {
                return NotFound();
            }

            var user = await _db.Users.FirstOrDefaultAsync(u => u.InviteToken == token);
            if (user == null)
            {
                return NotFound("Invalid or expired token.");
            }

            var model = new CompleteRegistrationViewModel
            {
                Token = token,
                Email = user.Email
            };

            return View(model);
        }

        [HttpPost]
        [Microsoft.AspNetCore.Authorization.AllowAnonymous]
        public async Task<IActionResult> CompleteRegistration(CompleteRegistrationViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var user = await _db.Users.FirstOrDefaultAsync(u => u.InviteToken == model.Token);
            if (user == null)
            {
                return NotFound("Invalid or expired token.");
            }

            // Hash password using IPasswordHasher to ensure a secure, standard hash
            user.PasswordHash = _passwordHasher.HashPassword(user, model.Password);
            user.SecurityStamp = Guid.NewGuid().ToString("N");
            user.Name = model.FullName;
            user.PhoneNumber = model.PhoneNumber;
            user.IsActive = true;
            user.InviteToken = null; // Clear token so it can't be used again

            _db.Users.Update(user);
            await _db.SaveChangesAsync();

            // Log the user in
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Name, user.Name),
                new Claim(ClaimTypes.Email, user.Email),
                new Claim(ClaimTypes.Role, user.Role ?? "User")
            };

            var claimsIdentity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            var authProperties = new AuthenticationProperties
            {
                IsPersistent = true,
                ExpiresUtc = DateTimeOffset.UtcNow.AddDays(30)
            };

            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                new ClaimsPrincipal(claimsIdentity),
                authProperties);

            return RedirectToAction("Index", "Home");
        }
    }
}
