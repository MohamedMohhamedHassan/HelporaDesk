using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Data.SqlClient;
using ServiceCore.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using System.Threading.RateLimiting;
using ServiceCore.Application.AdSync;
using ServiceCore.Application.Authorization;
using ServiceCore.Infrastructure.ActiveDirectory;
using ServiceCore.Infrastructure.Repositories;
using ServiceCore.Models;
System.AppDomain.CurrentDomain.AssemblyResolve += (sender, args) =>
{
    try
    {
        var asmName = new System.Reflection.AssemblyName(args.Name);
        var dllPath = System.IO.Path.Combine(System.AppDomain.CurrentDomain.BaseDirectory, asmName.Name + ".dll");
        if (System.IO.File.Exists(dllPath))
        {
            return System.Reflection.Assembly.LoadFrom(dllPath);
        }
    }
    catch { }
    return null;
};

var builder = WebApplication.CreateBuilder(args);
var localPreview = builder.Configuration.GetValue<bool>("LocalPreview:Enabled");

builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.KnownNetworks.Clear();
    options.KnownProxies.Clear();
});

builder.Services.Configure<Microsoft.AspNetCore.Http.Features.FormOptions>(options =>
{
    options.MultipartBodyLengthLimit = 524288000; // 500 MB
});

builder.WebHost.ConfigureKestrel(serverOptions =>
{
    serverOptions.Limits.MaxRequestBodySize = 524288000; // 500 MB
});

builder.Services.AddHttpsRedirection(options =>
{
    options.HttpsPort = 443;
    options.RedirectStatusCode = StatusCodes.Status308PermanentRedirect;
});

builder.Services.AddHsts(options =>
{
    options.MaxAge = TimeSpan.FromDays(365);
    options.IncludeSubDomains = true;
});

// Add services to the container.
builder.Services.AddControllersWithViews(options =>
{
    if (!localPreview)
    {
        options.Filters.Add<ServiceCore.Services.PermissionFilter>();
        options.Filters.Add<ServiceCore.Filters.AuditActionFilter>();
    }
    options.Filters.Add<ServiceCore.Filters.MvcAntiforgeryFilter>();
});

builder.Services.AddSignalR(options => {
    options.EnableDetailedErrors = true;
    options.MaximumReceiveMessageSize = 10 * 1024 * 1024; // 10MB
});

// Register HttpClient factory for external API calls (e.g. OpenAI)
builder.Services.AddHttpClient();
builder.Services.AddHealthChecks();

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddFixedWindowLimiter("login", limiter =>
    {
        limiter.PermitLimit = 10;
        limiter.Window = TimeSpan.FromMinutes(1);
        limiter.QueueLimit = 0;
    });
    options.AddFixedWindowLimiter("otp", limiter =>
    {
        limiter.PermitLimit = 10;
        limiter.Window = TimeSpan.FromMinutes(1);
        limiter.QueueLimit = 0;
    });
    options.AddFixedWindowLimiter("uploads", limiter =>
    {
        limiter.PermitLimit = 60;
        limiter.Window = TimeSpan.FromMinutes(10);
        limiter.QueueLimit = 2;
        limiter.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
    });
    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
    {
        if (context.Request.Path.StartsWithSegments("/api/upload", StringComparison.OrdinalIgnoreCase))
        {
            return RateLimitPartition.GetNoLimiter("upload-api");
        }

        var key = context.User.Identity?.IsAuthenticated == true
            ? $"user:{context.User.Identity.Name}"
            : $"ip:{context.Connection.RemoteIpAddress}";

        return RateLimitPartition.GetFixedWindowLimiter(key, _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 300,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0
        });
    });
});

builder.Services.AddScoped<ServiceCore.Services.IPermissionService, ServiceCore.Services.PermissionService>();
builder.Services.AddScoped<ServiceCore.Services.IAccessScopeService, ServiceCore.Services.AccessScopeService>();
builder.Services.AddScoped<ServiceCore.Services.IAccessScopeService, ServiceCore.Services.AccessScopeService>();
builder.Services.AddScoped<IEffectivePermissionService, EffectivePermissionService>();
builder.Services.AddScoped<IAuthorizationHandler, PermissionAuthorizationHandler>();
builder.Services.AddSingleton<IAuthorizationPolicyProvider, DynamicPermissionPolicyProvider>();

// Add authentication (cookie, Windows, and JWT) and authorization
builder.Services.AddAuthentication(options =>
    {
        options.DefaultAuthenticateScheme = CookieAuthenticationDefaults.AuthenticationScheme;
        options.DefaultChallengeScheme = CookieAuthenticationDefaults.AuthenticationScheme;
    })
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.AccessDeniedPath = "/Account/AccessDenied";
        options.ExpireTimeSpan = TimeSpan.FromDays(30);
        options.SlidingExpiration = true;
        options.Cookie.SecurePolicy = CookieSecurePolicy.Always;

        options.Events = new CookieAuthenticationEvents
        {
            OnValidatePrincipal = async context =>
            {
                var principal = context.Principal;
                if (principal == null)
                {
                    context.RejectPrincipal();
                    await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                    return;
                }

                var userIdStr = principal.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
                if (!int.TryParse(userIdStr, out int userId) || userId <= 0)
                {
                    context.RejectPrincipal();
                    await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                    return;
                }

                var cookieSecurityStamp = principal.FindFirst("SecurityStamp")?.Value;

                // Validate against database / memory cache
                var cache = context.HttpContext.RequestServices.GetRequiredService<Microsoft.Extensions.Caching.Memory.IMemoryCache>();
                var cacheKey = $"User_SecurityStamp_{userId}";

                if (!cache.TryGetValue<(string? stamp, bool isActive)>(cacheKey, out var cached))
                {
                    var dbFactory = context.HttpContext.RequestServices.GetRequiredService<Microsoft.EntityFrameworkCore.IDbContextFactory<ServiceCore.Data.ServiceCoreDbContext>>();
                    using var db = dbFactory.CreateDbContext();
                    var dbUser = await db.Users.AsNoTracking()
                        .Where(u => u.Id == userId)
                        .Select(u => new { u.SecurityStamp, u.IsActive })
                        .FirstOrDefaultAsync();

                    if (dbUser == null || !dbUser.IsActive)
                    {
                        context.RejectPrincipal();
                        await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                        return;
                    }

                    cached = (dbUser.SecurityStamp, dbUser.IsActive);
                    // Cache for 15 seconds to minimize DB hits on high concurrency while keeping logout instant
                    cache.Set(cacheKey, cached, TimeSpan.FromSeconds(15));
                }

                if (!cached.isActive)
                {
                    context.RejectPrincipal();
                    await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                    return;
                }

                // If user has a security stamp in DB, cookie MUST match it.
                // If cookie has no stamp or mismatched stamp, session is invalid (e.g. user logged out).
                if (!string.IsNullOrEmpty(cached.stamp) && !string.Equals(cached.stamp, cookieSecurityStamp, StringComparison.Ordinal))
                {
                    context.RejectPrincipal();
                    await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                }
            }
        };
    })
    .AddJwtBearer(options =>
    {
        var jwtKey = builder.Configuration["Jwt:Key"];
        if (string.IsNullOrWhiteSpace(jwtKey) || jwtKey.Length < 32)
            throw new InvalidOperationException("Jwt:Key must be supplied through a secure configuration provider and be at least 32 characters long.");
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = false,
            ValidateAudience = false,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
            ClockSkew = TimeSpan.FromMinutes(2)
        };
    });

builder.Services.AddAuthorization(options =>
{
    options.FallbackPolicy = new Microsoft.AspNetCore.Authorization.AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build();
});

// Email Service - Gmail SMTP for real email delivery
builder.Services.AddScoped<ServiceCore.Services.IEmailService, ServiceCore.Services.SmtpEmailService>();
// Notification Service
builder.Services.AddScoped<ServiceCore.Services.INotificationService, ServiceCore.Services.NotificationService>();
// Permission Service
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ServiceCore.Services.IPermissionService, ServiceCore.Services.PermissionService>();
builder.Services.AddScoped<IEffectivePermissionService, EffectivePermissionService>();
builder.Services.AddScoped<IAuthorizationHandler, PermissionAuthorizationHandler>();
builder.Services.AddSingleton<IAuthorizationPolicyProvider, DynamicPermissionPolicyProvider>();
builder.Services.AddTransient<Microsoft.AspNetCore.Authentication.IClaimsTransformation, EnterpriseClaimsTransformation>();
builder.Services.AddScoped<IActiveDirectoryConnectionFactory, ActiveDirectoryConnectionFactory>();
builder.Services.AddScoped<IActiveDirectoryUserSyncService, ActiveDirectoryUserSyncService>();
builder.Services.AddScoped<IActiveDirectoryGroupSyncService, ActiveDirectoryGroupSyncService>();
builder.Services.AddScoped<IActiveDirectoryOuSyncService, ActiveDirectoryOuSyncService>();
builder.Services.AddScoped<IGroupPolicySyncService, GroupPolicySyncService>();
builder.Services.AddScoped<IPermissionSyncOrchestrator, PermissionSyncOrchestrator>();
builder.Services.AddScoped<IActiveDirectoryUserRepository, ActiveDirectoryUserRepository>();
builder.Services.AddScoped<IActiveDirectoryGroupRepository, ActiveDirectoryGroupRepository>();
builder.Services.AddScoped<IGroupPolicyRepository, GroupPolicyRepository>();
builder.Services.AddScoped<IPermissionMappingRepository, PermissionMappingRepository>();
builder.Services.AddScoped<ISyncJobRepository, SyncJobRepository>();
builder.Services.AddScoped<IAuditLogRepository, AuditLogRepository>();
builder.Services.AddScoped<ServiceCore.Services.IAuditLogService, ServiceCore.Services.AuditLogService>();
builder.Services.AddSingleton<ServiceCore.Services.TaskFileStorage>();

var connectionString = RequireProductionConnectionString(builder.Configuration, localPreview);

// One explicit production target only. A failed connection is allowed to fail
// closed; no discovery, alternate endpoint, or fallback provider is registered.
builder.Services.AddSingleton<IDbContextFactory<ServiceCoreDbContext>>(_ =>
    new ServiceCore.Services.HelporaDbContextFactory(connectionString));

// Every scoped request resolves ServiceCoreDbContext via the custom factory
builder.Services.AddScoped<ServiceCoreDbContext>(sp =>
    sp.GetRequiredService<IDbContextFactory<ServiceCoreDbContext>>().CreateDbContext());

builder.Services.AddDbContext<VacanciesDbContext>(options =>
    options.UseSqlServer(connectionString));
// ─────────────────────────────────────────────────────────────────────────────

if (!localPreview)
{
    builder.Services.AddHostedService<AdSyncHostedService>();
    builder.Services.AddHostedService<ServiceCore.Workers.ChunkMergeWorker>();
    builder.Services.AddHostedService<ServiceCore.Workers.TransferWorker>();
    builder.Services.AddHostedService<ServiceCore.Workers.FallbackUploadSyncWorker>();
    builder.Services.AddHostedService<ServiceCore.Workers.PreviewWorker>();
}

builder.Services.AddScoped<ServiceCore.Services.IUserSelectionService, ServiceCore.Services.UserSelectionService>();
builder.Services.AddSingleton<ServiceCore.Services.JsonStringLocalizer>();
builder.Services.AddScoped<ServiceCore.Services.ISharedFileStorage, ServiceCore.Services.SharedFileStorage>();
builder.Services.AddHttpClient();
builder.Services.AddSingleton<ServiceCore.Services.ICurrencyExchangeService, ServiceCore.Services.CurrencyExchangeService>();

// AI Studio orchestrator
builder.Services.AddScoped<ServiceCore.AiStudio.IAiOrchestratorService, ServiceCore.AiStudio.AiOrchestratorService>();

var supportedCultures = new[] { "en", "ar" };
builder.Services.Configure<Microsoft.AspNetCore.Builder.RequestLocalizationOptions>(options =>
{
    options.SetDefaultCulture("en")
        .AddSupportedCultures(supportedCultures)
        .AddSupportedUICultures(supportedCultures);
});

// Register a password hasher for hashing user passwords when Identity isn't fully used
builder.Services.AddScoped<IPasswordHasher<ServiceCore.Models.User>, PasswordHasher<ServiceCore.Models.User>>();

// Local visual preview has no database connection; use memory for its session cache.
if (localPreview)
{
    builder.Services.AddDistributedMemoryCache();
}
else
{
    builder.Services.AddDistributedSqlServerCache(options =>
    {
        options.ConnectionString = connectionString;
        options.SchemaName = "dbo";
        options.TableName = "AspNetCache";
    });
}
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromHours(8);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
});

if (localPreview)
{
    // The ARB visual preview is deliberately database-free.
    var previewKeyPath = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "HelporaDesk.LocalPreview.Keys");
    System.IO.Directory.CreateDirectory(previewKeyPath);
    builder.Services.AddDataProtection()
        .SetApplicationName("HelporaDesk.LocalPreview")
        .PersistKeysToFileSystem(new System.IO.DirectoryInfo(previewKeyPath));
}
else
{
    builder.Services.AddDataProtection()
        .SetApplicationName("HelporaDesk")
        .PersistKeysToDbContext<ServiceCoreDbContext>();
}
// ─────────────────────────────────────────────────────────────────────────────

var app = builder.Build();

// Configure the HTTP request pipeline.
app.UseForwardedHeaders();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}
if (!localPreview)
    app.UseHttpsRedirection();

app.UseStaticFiles();
app.UseRouting();
app.UseRequestLocalization();
app.UseMiddleware<ServiceCore.Middleware.RequestProtectionMiddleware>();
app.UseRateLimiter();

app.UseSession();

app.UseAuthentication();
app.UseAuthorization();

// Ensure UserActivity is tracked
app.UseMiddleware<ServiceCore.Middlewares.UserActivityMiddleware>();
app.UseMiddleware<ServiceCore.Middlewares.PerformanceLoggingMiddleware>();

// Database schema changes are intentionally excluded from normal application startup.
// Migrations and legacy schema repairs require a separately reviewed deployment procedure.
// The legacy block remains below for controlled extraction/review only and is unreachable here.
if (LegacyStartupDatabaseInitializationEnabled())
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ServiceCoreDbContext>();
    var passwordHasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<ServiceCore.Models.User>>();
    try
    {
        // Ensure enterprise schema tables (Permissions, SyncJobs, AD tables, Indexes) exist
        ServiceCore.Data.EnterpriseSchemaInitializer.EnsureEnterpriseSchema(db);
        // Ensure AspNetCache table exists for distributed session
        db.Database.ExecuteSqlRaw(@"
            IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID('[dbo].[AspNetCache]') AND type = 'U')
            BEGIN
                CREATE TABLE [dbo].[AspNetCache] (
                    [Id]                         NVARCHAR(449)      COLLATE SQL_Latin1_General_CP1_CS_AS NOT NULL,
                    [Value]                      VARBINARY(MAX)     NOT NULL,
                    [ExpiresAtTime]              DATETIMEOFFSET(7)  NOT NULL,
                    [SlidingExpirationInSeconds] BIGINT             NULL,
                    [AbsoluteExpiration]         DATETIMEOFFSET(7)  NULL,
                    PRIMARY KEY ([Id])
                );
                CREATE NONCLUSTERED INDEX [Index_ExpiresAtTime] ON [dbo].[AspNetCache] ([ExpiresAtTime] ASC);
            END
        ");

        // One-time fix for missing ContractId column and primary key in production
        db.Database.ExecuteSqlRaw(@"
            IF OBJECT_ID('[Contracts]', 'U') IS NOT NULL AND NOT EXISTS (SELECT * FROM sys.key_constraints WHERE type = 'PK' AND parent_object_id = OBJECT_ID('[Contracts]'))
            BEGIN
                ALTER TABLE [Contracts] ADD CONSTRAINT [PK_Contracts] PRIMARY KEY ([Id]);
            END

            IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('[Tickets]') AND name = 'ContractId')
            BEGIN
                ALTER TABLE [Tickets] ADD [ContractId] INT NULL;
            END
            
            IF OBJECT_ID('[Contracts]', 'U') IS NOT NULL AND NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_Tickets_Contracts_ContractId')
            BEGIN
                ALTER TABLE [Tickets] ADD CONSTRAINT [FK_Tickets_Contracts_ContractId] FOREIGN KEY ([ContractId]) REFERENCES [Contracts] ([Id]);
            END

            IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('[MonitoringAgents]') AND name = 'LatestStateJson')
            BEGIN
                ALTER TABLE [MonitoringAgents] ADD [LatestStateJson] NVARCHAR(MAX) NULL;
            END

            IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('[Users]') AND name = 'AdUsername')
            BEGIN
                ALTER TABLE [Users] ADD [AdUsername] NVARCHAR(100) NULL;
            END

            IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('[Users]') AND name = 'SecurityStamp')
            BEGIN
                ALTER TABLE [Users] ADD [SecurityStamp] NVARCHAR(100) NULL;
            END

            IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID('[dbo].[ContractRenewals]') AND type = 'U')
            BEGIN
                CREATE TABLE [dbo].[ContractRenewals] (
                    [Id] INT IDENTITY(1,1) NOT NULL CONSTRAINT [PK_ContractRenewals] PRIMARY KEY,
                    [ContractId] INT NOT NULL,
                    [Title] NVARCHAR(200) NOT NULL,
                    [Details] NVARCHAR(MAX) NULL,
                    [PreviousTotalCost] DECIMAL(18,2) NOT NULL DEFAULT 0,
                    [NewTotalCost] DECIMAL(18,2) NOT NULL DEFAULT 0,
                    [Currency] NVARCHAR(10) NOT NULL DEFAULT 'EGP',
                    [PreviousStartDate] DATETIME2 NOT NULL,
                    [PreviousEndDate] DATETIME2 NOT NULL,
                    [NewStartDate] DATETIME2 NOT NULL,
                    [NewEndDate] DATETIME2 NOT NULL,
                    [NewRenewalDate] DATETIME2 NULL,
                    [InvoiceFileName] NVARCHAR(255) NULL,
                    [InvoiceFilePath] NVARCHAR(500) NULL,
                    [InvoiceFileSize] BIGINT NULL,
                    [AttachmentId] INT NULL,
                    [RenewedById] INT NULL,
                    [RenewedAt] DATETIME2 NOT NULL DEFAULT GETDATE(),
                    CONSTRAINT [FK_ContractRenewals_Contracts_ContractId] FOREIGN KEY ([ContractId]) REFERENCES [Contracts] ([Id]) ON DELETE CASCADE,
                    CONSTRAINT [FK_ContractRenewals_Users_RenewedById] FOREIGN KEY ([RenewedById]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION
                );
            END

            IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('[Contracts]') AND name = 'IsPaid')
            BEGIN
                ALTER TABLE [Contracts] ADD [IsPaid] BIT NOT NULL DEFAULT 0;
            END

            IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('[Contracts]') AND name = 'LastPaidAmount')
            BEGIN
                ALTER TABLE [Contracts] ADD [LastPaidAmount] DECIMAL(18,2) NULL;
            END

            IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('[Contracts]') AND name = 'LastPaidDate')
            BEGIN
                ALTER TABLE [Contracts] ADD [LastPaidDate] DATETIME2 NULL;
            END

            IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('[ContractRenewals]') AND name = 'IsPaid')
            BEGIN
                ALTER TABLE [ContractRenewals] ADD [IsPaid] BIT NOT NULL DEFAULT 0;
            END

            IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('[ContractRenewals]') AND name = 'PaidAmount')
            BEGIN
                ALTER TABLE [ContractRenewals] ADD [PaidAmount] DECIMAL(18,2) NOT NULL DEFAULT 0;
            END

            IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('[ContractRenewals]') AND name = 'PaidDate')
            BEGIN
                ALTER TABLE [ContractRenewals] ADD [PaidDate] DATETIME2 NULL;
            END

            IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('[ContractRenewals]') AND name = 'PaidReference')
            BEGIN
                ALTER TABLE [ContractRenewals] ADD [PaidReference] NVARCHAR(100) NULL;
            END

            IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('[Contracts]') AND name = 'PaymentType')
            BEGIN
                ALTER TABLE [Contracts] ADD [PaymentType] NVARCHAR(100) NULL;
            END

            IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('[Contracts]') AND name = 'PaidReference')
            BEGIN
                ALTER TABLE [Contracts] ADD [PaidReference] NVARCHAR(100) NULL;
            END

            IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('[ContractRenewals]') AND name = 'PaymentType')
            BEGIN
                ALTER TABLE [ContractRenewals] ADD [PaymentType] NVARCHAR(100) NULL;
            END

            IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID('[dbo].[ContractExtraLimits]') AND type = 'U')
            BEGIN
                CREATE TABLE [dbo].[ContractExtraLimits] (
                    [Id] INT IDENTITY(1,1) NOT NULL CONSTRAINT [PK_ContractExtraLimits] PRIMARY KEY,
                    [ContractId] INT NOT NULL,
                    [ContractRenewalId] INT NULL,
                    [Title] NVARCHAR(200) NOT NULL,
                    [Details] NVARCHAR(MAX) NULL,
                    [Price] DECIMAL(18,2) NOT NULL DEFAULT 0,
                    [Currency] NVARCHAR(10) NOT NULL DEFAULT 'EGP',
                    [DateAdded] DATETIME2 NOT NULL DEFAULT GETDATE(),
                    [InvoiceFileName] NVARCHAR(255) NULL,
                    [InvoiceFilePath] NVARCHAR(500) NULL,
                    [InvoiceFileSize] BIGINT NULL,
                    [AttachmentId] INT NULL,
                    [IsPaid] BIT NOT NULL DEFAULT 0,
                    [PaidAmount] DECIMAL(18,2) NULL,
                    [PaidDate] DATETIME2 NULL,
                    [PaymentType] NVARCHAR(100) NULL,
                    [PaidReference] NVARCHAR(100) NULL,
                    [CreatedById] INT NULL,
                    CONSTRAINT [FK_ContractExtraLimits_Contracts_ContractId] FOREIGN KEY ([ContractId]) REFERENCES [Contracts] ([Id]) ON DELETE CASCADE,
                    CONSTRAINT [FK_ContractExtraLimits_ContractRenewals_ContractRenewalId] FOREIGN KEY ([ContractRenewalId]) REFERENCES [ContractRenewals] ([Id]) ON DELETE NO ACTION,
                    CONSTRAINT [FK_ContractExtraLimits_Users_CreatedById] FOREIGN KEY ([CreatedById]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION
                );
            END

            IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('[ContractExtraLimits]') AND name = 'IsPaid')
            BEGIN
                ALTER TABLE [ContractExtraLimits] ADD [IsPaid] BIT NOT NULL DEFAULT 0;
            END

            IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('[ContractExtraLimits]') AND name = 'PaidAmount')
            BEGIN
                ALTER TABLE [ContractExtraLimits] ADD [PaidAmount] DECIMAL(18,2) NULL;
            END

            IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('[ContractExtraLimits]') AND name = 'PaidDate')
            BEGIN
                ALTER TABLE [ContractExtraLimits] ADD [PaidDate] DATETIME2 NULL;
            END

            IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('[ContractExtraLimits]') AND name = 'PaymentType')
            BEGIN
                ALTER TABLE [ContractExtraLimits] ADD [PaymentType] NVARCHAR(100) NULL;
            END

            IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('[ContractExtraLimits]') AND name = 'PaidReference')
            BEGIN
                ALTER TABLE [ContractExtraLimits] ADD [PaidReference] NVARCHAR(100) NULL;
            END

            -- Align contracts that have renewals:
            -- 1. Link extra limits created before renewal to the renewal record representing the previous period:
            IF OBJECT_ID('[ContractRenewals]', 'U') IS NOT NULL AND OBJECT_ID('[ContractExtraLimits]', 'U') IS NOT NULL
            BEGIN
                UPDATE el
                SET el.ContractRenewalId = (
                    SELECT TOP 1 r.Id FROM ContractRenewals r WHERE r.ContractId = el.ContractId ORDER BY r.RenewedAt ASC
                )
                FROM ContractExtraLimits el
                INNER JOIN Contracts c ON el.ContractId = c.Id
                INNER JOIN ContractRenewals r ON r.ContractId = c.Id
                WHERE el.ContractRenewalId IS NULL
                  AND el.DateAdded <= DATEADD(hour, 2, r.RenewedAt);

                -- 2. Reset ExtraSubscriptionPrice on contracts with renewals where all extra limits were for the old period:
                UPDATE c
                SET c.ExtraSubscriptionPrice = ISNULL((
                    SELECT SUM(el.Price) FROM ContractExtraLimits el WHERE el.ContractId = c.Id AND el.ContractRenewalId IS NULL
                ), 0)
                FROM Contracts c
                WHERE EXISTS (SELECT 1 FROM ContractRenewals r WHERE r.ContractId = c.Id);

                -- 3. Also ensure Contract.Value matches the latest renewal's NewTotalCost if renewals exist:
                UPDATE c
                SET c.Value = r.NewTotalCost
                FROM Contracts c
                INNER JOIN (
                    SELECT ContractId, NewTotalCost, ROW_NUMBER() OVER(PARTITION BY ContractId ORDER BY RenewedAt DESC) as rn
                    FROM ContractRenewals
                ) r ON r.ContractId = c.Id AND r.rn = 1;

                -- 4. Deduplicate ContractPayments for contracts where multiple payments were created during renewal edits:
                ;WITH NumberedPayments AS (
                    SELECT Id, ContractId, ROW_NUMBER() OVER(PARTITION BY ContractId ORDER BY PaymentDate DESC, Id DESC) as rn
                    FROM ContractPayments
                    WHERE ContractId IN (SELECT ContractId FROM ContractRenewals)
                )
                DELETE FROM ContractPayments
                WHERE Id IN (
                    SELECT Id FROM NumberedPayments WHERE rn > 1
                );
            END
        ");

        // Ensure TicketPriorities has SlaHours column and seed defaults
        db.Database.ExecuteSqlRaw(@"
            IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('[TicketPriorities]') AND name = 'SlaHours')
            BEGIN
                ALTER TABLE [TicketPriorities] ADD [SlaHours] INT NOT NULL DEFAULT 24;
            END
        ");

        // Seed default SLA values
        db.Database.ExecuteSqlRaw(@"
            UPDATE [TicketPriorities] SET [SlaHours] = 4 WHERE [Name] = 'Critical' AND [SlaHours] = 24;
            UPDATE [TicketPriorities] SET [SlaHours] = 8 WHERE [Name] = 'High' AND [SlaHours] = 24;
            UPDATE [TicketPriorities] SET [SlaHours] = 48 WHERE [Name] = 'Low' AND [SlaHours] = 24;
        ");

        // Ensure TaskUploadSessions and related tables exist
        db.Database.ExecuteSqlRaw(@"
            IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID('[TaskUploadSessions]') AND type in (N'U'))
            BEGIN
                CREATE TABLE [TaskUploadSessions] (
                    [Id] NVARCHAR(36) NOT NULL CONSTRAINT [PK_TaskUploadSessions] PRIMARY KEY,
                    [FileName] NVARCHAR(512) NOT NULL,
                    [FileExtension] NVARCHAR(20) NOT NULL,
                    [TotalSize] BIGINT NOT NULL,
                    [TotalChunks] INT NOT NULL,
                    [ReceivedChunks] INT NOT NULL,
                    [Status] NVARCHAR(20) NOT NULL,
                    [TempPath] NVARCHAR(1024) NOT NULL,
                    [FinalPath] NVARCHAR(1024) NULL,
                    [Sha256Source] NVARCHAR(64) NULL,
                    [Sha256Destination] NVARCHAR(64) NULL,
                    [ErrorMessage] NVARCHAR(500) NULL,
                    [ProjectTaskId] INT NOT NULL,
                    [UserId] INT NOT NULL,
                    [CreatedAt] DATETIME2 NOT NULL,
                    [UpdatedAt] DATETIME2 NULL,
                    [RetryCount] INT NOT NULL,
                    CONSTRAINT [FK_TaskUploadSessions_ProjectTasks_ProjectTaskId] FOREIGN KEY ([ProjectTaskId]) REFERENCES [ProjectTasks] ([Id]) ON DELETE CASCADE,
                    CONSTRAINT [FK_TaskUploadSessions_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION
                );
            END

            IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('[Attachments]') AND name = 'FileSize')
            BEGIN
                ALTER TABLE [Attachments] ADD [FileSize] BIGINT NOT NULL DEFAULT 0;
            END

            IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('[Attachments]') AND name = 'Status')
            BEGIN
                ALTER TABLE [Attachments] ADD [Status] NVARCHAR(MAX) NOT NULL DEFAULT 'Ready';
            END

            IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('[Attachments]') AND name = 'UploadSessionId')
            BEGIN
                ALTER TABLE [Attachments] ADD [UploadSessionId] NVARCHAR(MAX) NULL;
            END
        ");

        db.Database.ExecuteSqlRaw(@"
            IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID('[AssetStatuses]') AND type in (N'U'))
            BEGIN
                CREATE TABLE [AssetStatuses] (
                    [Id] INT IDENTITY(1,1) NOT NULL CONSTRAINT [PK_AssetStatuses] PRIMARY KEY,
                    [Name] NVARCHAR(50) NOT NULL
                );
                
                INSERT INTO [AssetStatuses] ([Name]) VALUES 
                ('Available'), 
                ('In Use'), 
                ('Under Maintenance'), 
                ('Retired'), 
                ('Disposed'),
                ('Stock');
            END
        ");

        // Ensure UserLoginAttempts and UserMfaOtps tables exist
        db.Database.ExecuteSqlRaw(@"
            IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID('[UserLoginAttempts]') AND type = 'U')
            BEGIN
                CREATE TABLE [UserLoginAttempts] (
                    [Id] INT IDENTITY(1,1) NOT NULL CONSTRAINT [PK_UserLoginAttempts] PRIMARY KEY,
                    [UserId] INT NOT NULL,
                    [AttemptedAt] DATETIME2 NOT NULL,
                    [IsSuccessful] BIT NOT NULL,
                    CONSTRAINT [FK_UserLoginAttempts_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([Id]) ON DELETE CASCADE
                );
            END

            IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('[UserLoginAttempts]') AND name = 'IpAddress')
            BEGIN
                ALTER TABLE [UserLoginAttempts] ADD [IpAddress] NVARCHAR(64) NULL;
            END

            IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('[UserLoginAttempts]') AND name = 'UserAgent')
            BEGIN
                ALTER TABLE [UserLoginAttempts] ADD [UserAgent] NVARCHAR(256) NULL;
            END

            IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID('[UserMfaOtps]') AND type = 'U')
            BEGIN
                CREATE TABLE [UserMfaOtps] (
                    [Id] INT IDENTITY(1,1) NOT NULL CONSTRAINT [PK_UserMfaOtps] PRIMARY KEY,
                    [UserId] INT NOT NULL,
                    [CodeHash] NVARCHAR(128) NOT NULL,
                    [CreatedAt] DATETIME2 NOT NULL,
                    [ExpiresAt] DATETIME2 NOT NULL,
                    [UsedAt] DATETIME2 NULL,
                    [AttemptCount] INT NOT NULL DEFAULT 0,
                    CONSTRAINT [FK_UserMfaOtps_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([Id]) ON DELETE CASCADE
                );
                CREATE INDEX [IX_UserMfaOtps_UserId_ExpiresAt] ON [UserMfaOtps] ([UserId], [ExpiresAt]);
            END

            IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('[Contracts]') AND name = 'CanPurchaseExtraSubscription')
            BEGIN
                ALTER TABLE [Contracts] ADD [CanPurchaseExtraSubscription] BIT NOT NULL DEFAULT 0;
            END

            IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('[Contracts]') AND name = 'ExtraSubscriptionDetails')
            BEGIN
                ALTER TABLE [Contracts] ADD [ExtraSubscriptionDetails] NVARCHAR(MAX) NULL;
            END

            IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('[Contracts]') AND name = 'ExtraSubscriptionPrice')
            BEGIN
                ALTER TABLE [Contracts] ADD [ExtraSubscriptionPrice] DECIMAL(18,2) NOT NULL DEFAULT 0;
            END

            IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('[Assets]') AND name = 'Description')
            BEGIN
                ALTER TABLE [Assets] ADD [Description] NVARCHAR(MAX) NULL;
            END

            IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('[Assets]') AND name = 'CustodyDocumentName')
            BEGIN
                ALTER TABLE [Assets] ADD [CustodyDocumentName] NVARCHAR(255) NULL;
            END

            IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('[Assets]') AND name = 'CustodyDocumentPath')
            BEGIN
                ALTER TABLE [Assets] ADD [CustodyDocumentPath] NVARCHAR(500) NULL;
            END

            IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('[Assets]') AND name = 'CustodyDocumentSize')
            BEGIN
                ALTER TABLE [Assets] ADD [CustodyDocumentSize] BIGINT NULL;
            END

            IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('[Assets]') AND name = 'CustodyDocumentUploadedAt')
            BEGIN
                ALTER TABLE [Assets] ADD [CustodyDocumentUploadedAt] DATETIME2 NULL;
            END

            IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('[Users]') AND name = 'Position')
            BEGIN
                ALTER TABLE [Users] ADD [Position] NVARCHAR(150) NULL;
            END

            IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('[Users]') AND name = 'ReportsToId')
            BEGIN
                ALTER TABLE [Users] ADD [ReportsToId] INT NULL;
            END

            IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('[Users]') AND name = 'IsOrgTop')
            BEGIN
                ALTER TABLE [Users] ADD [IsOrgTop] BIT NOT NULL DEFAULT 0;
            END

            IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('[Users]') AND name = 'IsHiddenFromOrgChart')
            BEGIN
                ALTER TABLE [Users] ADD [IsHiddenFromOrgChart] BIT NOT NULL DEFAULT 0;
            END

            IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('[Users]') AND name = 'OrgChartOrder')
            BEGIN
                ALTER TABLE [Users] ADD [OrgChartOrder] INT NOT NULL DEFAULT 0;
            END

            IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID('[OpenVacancies]') AND type = 'U')
            BEGIN
                CREATE TABLE [OpenVacancies] (
                    [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
                    [JobTitle] NVARCHAR(200) NOT NULL,
                    [Department] NVARCHAR(100) NULL,
                    [LocationId] INT NULL,
                    [Responsibilities] NVARCHAR(MAX) NOT NULL,
                    [Requirements] NVARCHAR(MAX) NOT NULL,
                    [NotificationEmail] NVARCHAR(200) NULL,
                    [Status] NVARCHAR(50) NOT NULL DEFAULT 'Open',
                    [CreatedById] INT NULL,
                    [CreatedAt] DATETIME2 NOT NULL DEFAULT GETDATE(),
                    [UpdatedAt] DATETIME2 NULL
                );
            END

            IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID('[VacancyApplications]') AND type = 'U')
            BEGIN
                CREATE TABLE [VacancyApplications] (
                    [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
                    [OpenVacancyId] INT NOT NULL,
                    [ApplicantName] NVARCHAR(150) NOT NULL,
                    [Age] INT NULL,
                    [PhoneNumber] NVARCHAR(50) NOT NULL,
                    [Email] NVARCHAR(150) NULL,
                    [CvFileName] NVARCHAR(255) NULL,
                    [CvFilePath] NVARCHAR(500) NULL,
                    [CvFileSize] BIGINT NULL,
                    [Notes] NVARCHAR(MAX) NULL,
                    [Status] NVARCHAR(50) NOT NULL DEFAULT 'New',
                    [SubmittedAt] DATETIME2 NOT NULL DEFAULT GETDATE(),
                    CONSTRAINT [FK_VacancyApplications_OpenVacancies] FOREIGN KEY ([OpenVacancyId]) REFERENCES [OpenVacancies]([Id]) ON DELETE CASCADE
                );
            END
        ");

        // Automatic migration execution was intentionally removed.
        // Apply only through a separately reviewed, offline deployment procedure.

        // System update notification seeder to all users
        var updateTitle = "System Update: New Features & Fixes";
        var updateMessage = "We've added multi-file upload support, fixed project lead displays, updated AI Chat to the NVIDIA FLUX model, resolved team filtering, enabled right-click copy/paste in descriptions, and made links in task comments clickable.";
        bool alreadyNotified = db.Notifications.Any(n => n.Title == updateTitle);
        if (!alreadyNotified)
        {
            var activeUsers = db.Users.Where(u => u.IsActive).ToList();
            foreach (var user in activeUsers)
            {
                db.Notifications.Add(new Notification
                {
                    UserId = user.Id,
                    LocationId = user.LocationId,
                    Title = updateTitle,
                    Message = updateMessage,
                    CreatedAt = ServiceCore.Helpers.CairoTime.Now,
                    IsRead = false
                });
            }
            db.SaveChanges();
        }
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Database migration failed: {ex.Message}");
    }
}
// Removing automatic seeding logic to prevent demo data recreation.

app.MapHub<ServiceCore.Hubs.MonitoringHub>("/monitoringHub");
app.MapGet("/health", () => Results.Ok(new { status = "Healthy", server = Environment.MachineName, time = DateTime.UtcNow })).AllowAnonymous();

app.MapControllerRoute(
    name: "default",
    pattern: localPreview ? "{controller=LocalPreview}/{action=Index}/{id?}" : "{controller=Home}/{action=Index}/{id?}");

app.Run();

static string RequireProductionConnectionString(IConfiguration configuration, bool localPreview)
{
    if (localPreview)
        return string.Empty;

    var defaultConnection = configuration.GetConnectionString("DefaultConnection");
    if (string.IsNullOrWhiteSpace(defaultConnection))
        throw new InvalidOperationException("Production DefaultConnection is required; database selection fails closed.");

    var builder = new SqlConnectionStringBuilder(defaultConnection);
    var approvedDatabaseServer = "192.168.1.164";
    if (!string.Equals(builder.DataSource, approvedDatabaseServer, StringComparison.OrdinalIgnoreCase))
        throw new InvalidOperationException("Production database server must be 192.168.1.164; alternate endpoints are rejected.");
    if (!string.Equals(builder.InitialCatalog, "SG_Portal_DB", StringComparison.OrdinalIgnoreCase))
        throw new InvalidOperationException("Production database must be SG_Portal_DB; alternate databases are rejected.");

    // Require explicit values so a provider/version default cannot weaken TLS.
    if (!string.Equals(builder["Encrypt"]?.ToString(), "True", StringComparison.OrdinalIgnoreCase))
        throw new InvalidOperationException("Production SQL connection must explicitly set Encrypt=True.");
    if (!string.Equals(builder["TrustServerCertificate"]?.ToString(), "False", StringComparison.OrdinalIgnoreCase))
        throw new InvalidOperationException("Production SQL connection must explicitly set TrustServerCertificate=False.");

    builder.ConnectTimeout = configuration.GetValue("Database:ConnectTimeoutSeconds", 30);
    builder.ConnectRetryCount = 3;
    builder.ConnectRetryInterval = 5;
    builder.MultiSubnetFailover = false;
    return builder.ConnectionString;
}

// Deliberately hard-disabled. Database schema changes require a separately
// reviewed deployment procedure and must never occur during web startup.
static bool LegacyStartupDatabaseInitializationEnabled() => false;
