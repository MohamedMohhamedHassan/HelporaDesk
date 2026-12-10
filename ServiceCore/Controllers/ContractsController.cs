using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ServiceCore.Helpers;
using Microsoft.EntityFrameworkCore;
using ServiceCore.Data;
using ServiceCore.Models;
using System.Security.Claims;
using Microsoft.AspNetCore.Http;

namespace ServiceCore.Controllers
{
    [Authorize]
    public class ContractsController : Controller
    {
        private readonly ServiceCoreDbContext _db;
        private readonly IWebHostEnvironment _env;
        private readonly ServiceCore.Services.ISharedFileStorage _fileStorage;
        private readonly ServiceCore.Services.IPermissionService _permissionService;
        private readonly ServiceCore.Services.ICurrencyExchangeService _currencyService;
        private readonly ServiceCore.Services.IAccessScopeService _accessScopeService;

        public ContractsController(
            ServiceCoreDbContext db,
            IWebHostEnvironment env,
            ServiceCore.Services.ISharedFileStorage fileStorage,
            ServiceCore.Services.IPermissionService permissionService,
            ServiceCore.Services.ICurrencyExchangeService currencyService,
            ServiceCore.Services.IAccessScopeService accessScopeService)
        {
            _db = db;
            _env = env;
            _fileStorage = fileStorage;
            _permissionService = permissionService;
            _currencyService = currencyService;
            _accessScopeService = accessScopeService;
        }

        // --- DASHBOARD ---
        public async Task<IActionResult> Index()
        {
            var userIdString = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            var userId = int.TryParse(userIdString, out int id) ? id : 0;
            var role = User.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value ?? string.Empty;

            var currentUser = _db.Users.AsNoTracking().FirstOrDefault(u => u.Id == userId);
            int? userLocationId = HttpContext.ResolveEffectiveLocationId(currentUser?.LocationId);

            var query = _db.Contracts
                .Include(c => c.Vendor)
                .Include(c => c.ContractType)
                .Include(c => c.Payments)
                .Include(c => c.Renewals)
                .Include(c => c.ExtraLimits)
                .Where(c => c.Status == "Active")
                .AsQueryable();

            if (!User.IsInRole("Admin"))
            {
                var scopeLocations = await _accessScopeService.GetAllowedLocationIdsAsync(User, "Contracts");
                query = scopeLocations.Count == 0 ? query.Where(_ => false) : query.Where(c => c.LocationId.HasValue && scopeLocations.Contains(c.LocationId.Value));
            }

            if (userLocationId.HasValue)
                query = query.Where(c => c.LocationId == null || c.LocationId == userLocationId.Value);

            var activeContracts = await query.ToListAsync();

            // Auto-align contracts having renewals to active renewal values:
            bool needSaveIndex = false;
            foreach (var c in activeContracts)
            {
                var latestRn = c.Renewals?.OrderByDescending(r => r.RenewedAt).FirstOrDefault();
                if (latestRn != null)
                {
                    if (c.Value != latestRn.NewTotalCost)
                    {
                        c.Value = latestRn.NewTotalCost;
                        needSaveIndex = true;
                    }
                    var currentExtra = c.ExtraLimits?.Where(el => el.ContractRenewalId == null).Sum(el => el.Price) ?? 0m;
                    if (c.ExtraSubscriptionPrice != currentExtra)
                    {
                        c.ExtraSubscriptionPrice = currentExtra;
                        needSaveIndex = true;
                    }
                    if (latestRn.IsPaid && (!c.IsPaid || c.LastPaidAmount != (latestRn.PaidAmount > 0 ? latestRn.PaidAmount : latestRn.NewTotalCost)))
                    {
                        c.IsPaid = true;
                        c.LastPaidAmount = latestRn.PaidAmount > 0 ? latestRn.PaidAmount : latestRn.NewTotalCost;
                        c.LastPaidDate = latestRn.PaidDate ?? latestRn.RenewedAt;
                        c.PaymentType = latestRn.PaymentType;
                        needSaveIndex = true;
                    }
                }
            }
            if (needSaveIndex)
            {
                await _db.SaveChangesAsync();
            }

            // EGP conversion rates dynamically fetched from Fawaz Ahmed Exchange API
            var rates = await _currencyService.GetRatesRelativeToEgpAsync();

            // Total Active Value: calculate based on active contracts and current payment contracts
            decimal totalEgp = activeContracts.Sum(c =>
            {
                var latestRn = c.Renewals?.OrderByDescending(r => r.RenewedAt).FirstOrDefault();
                decimal baseCost = latestRn != null ? latestRn.NewTotalCost : c.Value;
                decimal extraCost = c.ExtraLimits?.Where(el => el.ContractRenewalId == null).Sum(el => el.Price) ?? c.ExtraSubscriptionPrice;
                decimal contractVal = baseCost + extraCost;
                return contractVal * (rates.TryGetValue(c.Currency ?? "EGP", out var r) ? r : 1m);
            });

            // Current payment contracts calculation
            decimal totalPaymentsEgp = activeContracts
                .Where(c => c.Payments != null && c.Payments.Any())
                .Sum(c => c.Payments.Sum(p => p.Amount) * (rates.TryGetValue(c.Currency ?? "EGP", out var r) ? r : 1m));

            // Total Paid calculation across active contracts (payments + marked paid subscriptions)
            decimal paidPaymentsEgp = activeContracts.Sum(c =>
            {
                decimal paid = GetContractPaidAmount(c);
                return paid * (rates.TryGetValue(c.Currency ?? "EGP", out var r) ? r : 1m);
            });

            decimal pendingPaymentsEgp = activeContracts
                .Where(c => c.Payments != null && c.Payments.Any())
                .Sum(c => c.Payments.Where(p => p.Status != "Paid").Sum(p => p.Amount) * (rates.TryGetValue(c.Currency ?? "EGP", out var r) ? r : 1m));

            int paymentContractsCount = activeContracts.Count(c => (c.Payments != null && c.Payments.Any()) || c.IsPaid);
            int paidContractsCount = activeContracts.Count(c => GetContractPaidAmount(c) > 0);

            var expiringSoonCount = await _db.Contracts
                .CountAsync(c => c.Status == "Active" && c.EndDate <= ServiceCore.Helpers.CairoTime.Now.AddDays(30));

            var inactiveCount = await _db.Contracts
                .CountAsync(c => c.Status == "Expired" || c.Status == "Terminated" || c.Status == "Cancelled");

            ViewBag.ExpiringSoon = expiringSoonCount;
            ViewBag.TotalValueEgp = totalEgp;
            ViewBag.TotalPaymentsEgp = totalPaymentsEgp;
            ViewBag.PaidPaymentsEgp = paidPaymentsEgp;
            ViewBag.TotalPaidEgp = paidPaymentsEgp;
            ViewBag.PendingPaymentsEgp = pendingPaymentsEgp;
            ViewBag.PaymentContractsCount = paymentContractsCount;
            ViewBag.PaidContractsCount = paidContractsCount;
            ViewBag.InactiveCount = inactiveCount;
            ViewBag.Rates = rates;

            return View(activeContracts);
        }

        // --- EXPIRING SOON PAGE ---
        public async Task<IActionResult> ExpiringSoon(int days = 30)
        {
            var contracts = await _db.Contracts
                .Include(c => c.Vendor)
                .Include(c => c.ContractType)
                .Where(c => c.Status == "Active" && c.EndDate <= ServiceCore.Helpers.CairoTime.Now.AddDays(days))
                .OrderBy(c => c.EndDate)
                .ToListAsync();

            ViewBag.Days = days;
            return View(contracts);
        }

        // --- EXPIRED / STOPPED PAGE ---
        public async Task<IActionResult> ExpiredStopped()
        {
            var contracts = await _db.Contracts
                .Include(c => c.Vendor)
                .Include(c => c.ContractType)
                .Where(c => c.Status == "Expired" || c.Status == "Terminated" || c.Status == "Cancelled")
                .OrderByDescending(c => c.EndDate)
                .ToListAsync();

            var rates = await _currencyService.GetRatesRelativeToEgpAsync();
            ViewBag.Rates = rates;
            return View(contracts);
        }

        // --- CONTRACTS CRUD ---
        public async Task<IActionResult> Details(int id)
        {
            var contract = await _db.Contracts
                .Include(c => c.Vendor)
                .Include(c => c.ContractType)
                .Include(c => c.AssignedTo)
                .Include(c => c.Attachments)
                .Include(c => c.Approvals)
                .Include(c => c.Payments)
                .Include(c => c.Renewals.OrderByDescending(r => r.RenewedAt))
                    .ThenInclude(r => r.RenewedBy)
                .Include(c => c.Renewals.OrderByDescending(r => r.RenewedAt))
                    .ThenInclude(r => r.Attachment)
                .Include(c => c.Renewals.OrderByDescending(r => r.RenewedAt))
                    .ThenInclude(r => r.ExtraLimits)
                .Include(c => c.ExtraLimits.OrderByDescending(el => el.DateAdded))
                    .ThenInclude(el => el.Attachment)
                .Include(c => c.ExtraLimits.OrderByDescending(el => el.DateAdded))
                    .ThenInclude(el => el.ContractRenewal)
                .Include(c => c.History)
                    .ThenInclude(h => h.ChangedBy)
                .FirstOrDefaultAsync(m => m.Id == id);

            if (contract == null) return NotFound();

            bool needSaveDetails = false;
            var latestRn = contract.Renewals?.OrderByDescending(r => r.RenewedAt).FirstOrDefault();
            if (latestRn != null)
            {
                if (contract.Value != latestRn.NewTotalCost)
                {
                    contract.Value = latestRn.NewTotalCost;
                    needSaveDetails = true;
                }
                var currentExtra = contract.ExtraLimits?.Where(el => el.ContractRenewalId == null).Sum(el => el.Price) ?? 0m;
                if (contract.ExtraSubscriptionPrice != currentExtra)
                {
                    contract.ExtraSubscriptionPrice = currentExtra;
                    needSaveDetails = true;
                }
                if (latestRn.IsPaid && (!contract.IsPaid || contract.LastPaidAmount != (latestRn.PaidAmount > 0 ? latestRn.PaidAmount : latestRn.NewTotalCost)))
                {
                    contract.IsPaid = true;
                    contract.LastPaidAmount = latestRn.PaidAmount > 0 ? latestRn.PaidAmount : latestRn.NewTotalCost;
                    contract.LastPaidDate = latestRn.PaidDate ?? latestRn.RenewedAt;
                    contract.PaymentType = latestRn.PaymentType;
                    needSaveDetails = true;
                }
            }
            if (needSaveDetails)
            {
                await _db.SaveChangesAsync();
            }

            var rates = await _currencyService.GetRatesRelativeToEgpAsync();
            ViewBag.Rates = rates;

            return View(contract);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RenewSubscription(
            int contractId,
            string title,
            string? details,
            decimal newTotalCost,
            DateTime newStartDate,
            DateTime newEndDate,
            DateTime? newRenewalDate,
            IFormFile? invoiceFile,
            bool isPaid = false,
            string? paymentType = null,
            string? paidReference = null)
        {
            var contract = await _db.Contracts
                .Include(c => c.Attachments)
                .Include(c => c.Payments)
                .FirstOrDefaultAsync(c => c.Id == contractId);

            if (contract == null) return NotFound();

            bool canRenew = await _permissionService.HasPermissionAsync(User, ServiceCore.Constants.Permissions.Contracts_Edit)
                || await _permissionService.HasPermissionAsync(User, ServiceCore.Constants.Permissions.Contracts_Manage)
                || User.IsInRole("Admin");

            if (!canRenew) return Forbid();

            if (string.IsNullOrWhiteSpace(title))
            {
                TempData["Error"] = "Renewal title is required.";
                return RedirectToAction(nameof(Details), new { id = contractId });
            }

            if (newEndDate <= newStartDate)
            {
                TempData["Error"] = "End date must be greater than start date.";
                return RedirectToAction(nameof(Details), new { id = contractId });
            }

            int? currentUserId = GetCurrentUserId();

            // 1. Capture old snapshot
            var previousTotalCost = contract.TotalValue;
            var previousStartDate = contract.StartDate;
            var previousEndDate = contract.EndDate;

            // 2. Handle invoice upload if provided
            ContractAttachment? invoiceAttachment = null;
            string? invoiceRelPath = null;
            long? invoiceSize = null;
            string? invoiceFileName = null;

            if (invoiceFile != null && invoiceFile.Length > 0)
            {
                invoiceFileName = Path.GetFileName(invoiceFile.FileName);
                var (relPath, physPath, fileSize) = await _fileStorage.SaveFileAsync(invoiceFile, "contracts");
                invoiceRelPath = relPath;
                invoiceSize = fileSize;

                invoiceAttachment = new ContractAttachment
                {
                    ContractId = contract.Id,
                    FileName = $"[Invoice] {invoiceFileName}",
                    FilePath = relPath,
                    FileType = invoiceFile.ContentType,
                    FileSize = fileSize,
                    UploadedById = currentUserId,
                    UploadedAt = ServiceCore.Helpers.CairoTime.Now
                };

                _db.ContractAttachments.Add(invoiceAttachment);
                await _db.SaveChangesAsync(); // generate ID
            }

            // 3. Create ContractRenewal record
            var renewal = new ContractRenewal
            {
                ContractId = contract.Id,
                Title = title.Trim(),
                Details = details?.Trim(),
                PreviousTotalCost = previousTotalCost,
                NewTotalCost = newTotalCost,
                Currency = contract.Currency ?? "EGP",
                PreviousStartDate = previousStartDate,
                PreviousEndDate = previousEndDate,
                NewStartDate = newStartDate,
                NewEndDate = newEndDate,
                NewRenewalDate = newRenewalDate,
                InvoiceFileName = invoiceFileName,
                InvoiceFilePath = invoiceRelPath,
                InvoiceFileSize = invoiceSize,
                AttachmentId = invoiceAttachment?.Id,
                RenewedById = currentUserId,
                RenewedAt = ServiceCore.Helpers.CairoTime.Now,
                IsPaid = isPaid,
                PaidAmount = isPaid ? newTotalCost : 0m,
                PaidDate = isPaid ? ServiceCore.Helpers.CairoTime.Now : null,
                PaymentType = isPaid ? paymentType : null,
                PaidReference = isPaid ? paidReference : null
            };
            _db.ContractRenewals.Add(renewal);
            await _db.SaveChangesAsync(); // generate ID

            // 4. Archive old extra limits from previous period to this renewal record:
            var oldExtraLimits = await _db.ContractExtraLimits
                .Where(el => el.ContractId == contract.Id && el.ContractRenewalId == null)
                .ToListAsync();
            foreach (var oel in oldExtraLimits)
            {
                oel.ContractRenewalId = renewal.Id;
            }

            // 5. Update the Contract itself:
            contract.Value = newTotalCost;
            contract.StartDate = newStartDate;
            contract.EndDate = newEndDate;
            contract.RenewalDate = newRenewalDate ?? (newEndDate.AddDays(-30) > newStartDate ? newEndDate.AddDays(-30) : newEndDate);
            contract.ExtraSubscriptionPrice = 0; // Reset extra limits for the new active subscription!
            contract.ExtraSubscriptionDetails = null;

            if (contract.Status == "Expired" || contract.Status == "Terminated" || contract.Status == "Cancelled")
            {
                contract.Status = "Active";
            }

            if (isPaid)
            {
                contract.IsPaid = true;
                contract.LastPaidAmount = newTotalCost;
                contract.LastPaidDate = ServiceCore.Helpers.CairoTime.Now;
                contract.PaymentType = paymentType;
                contract.PaidReference = paidReference;

                // Edit existing payment - do NOT insert duplicate payment record:
                var existingPayment = contract.Payments.OrderByDescending(p => p.PaymentDate ?? p.DueDate).FirstOrDefault();
                if (existingPayment != null)
                {
                    existingPayment.Amount = newTotalCost;
                    existingPayment.DueDate = ServiceCore.Helpers.CairoTime.Now;
                    existingPayment.PaymentDate = ServiceCore.Helpers.CairoTime.Now;
                    existingPayment.Status = "Paid";
                    existingPayment.Reference = !string.IsNullOrWhiteSpace(paidReference) ? paidReference : (!string.IsNullOrWhiteSpace(paymentType) ? $"{paymentType} - {title}" : $"Renewed Subscription - {title}");
                }
                else
                {
                    _db.ContractPayments.Add(new ContractPayment
                    {
                        ContractId = contract.Id,
                        Amount = newTotalCost,
                        DueDate = ServiceCore.Helpers.CairoTime.Now,
                        PaymentDate = ServiceCore.Helpers.CairoTime.Now,
                        Status = "Paid",
                        Reference = !string.IsNullOrWhiteSpace(paidReference) ? paidReference : (!string.IsNullOrWhiteSpace(paymentType) ? $"{paymentType} - {title}" : $"Renewed Subscription - {title}")
                    });
                }
            }

            contract.UpdatedAt = ServiceCore.Helpers.CairoTime.Now;

            // 6. Add to ContractHistory
            var invoiceNote = invoiceFileName != null ? $" Invoice: {invoiceFileName}." : "";
            var paidNote = isPaid ? $" Paid: {contract.Currency} {newTotalCost:N2} via {paymentType ?? "payment"}." : "";
            await LogHistory(contract.Id, "Subscription Renewed",
                $"Renewed '{title}': Cost {contract.Currency} {previousTotalCost:N2} -> {contract.Currency} {newTotalCost:N2}. Period: {newStartDate:MMM dd, yyyy} to {newEndDate:MMM dd, yyyy}.{paidNote}{invoiceNote}");

            await _db.SaveChangesAsync();

            TempData["Success"] = "Subscription renewed successfully! Old invoice and period have been archived in history.";
            return RedirectToAction(nameof(Details), new { id = contractId });
        }

        // --- EDIT RENEWAL ---
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditRenewal(
            int renewalId,
            int contractId,
            string title,
            decimal newTotalCost,
            DateTime newStartDate,
            DateTime newEndDate,
            DateTime? newRenewalDate,
            string? details,
            bool isPaid,
            decimal? paidAmount,
            DateTime? paidDate,
            string? paymentType,
            string? paidReference,
            IFormFile? invoiceFile)
        {
            var contract = await _db.Contracts
                .Include(c => c.Renewals)
                .Include(c => c.Payments)
                .Include(c => c.Attachments)
                .Include(c => c.ExtraLimits)
                .FirstOrDefaultAsync(c => c.Id == contractId);

            if (contract == null) return NotFound();

            bool canEdit = await _permissionService.HasPermissionAsync(User, ServiceCore.Constants.Permissions.Contracts_Edit)
                || await _permissionService.HasPermissionAsync(User, ServiceCore.Constants.Permissions.Contracts_Manage)
                || User.IsInRole("Admin");

            if (!canEdit) return Forbid();

            var renewal = contract.Renewals.FirstOrDefault(r => r.Id == renewalId);
            if (renewal == null) return NotFound("Renewal record not found.");

            if (string.IsNullOrWhiteSpace(title))
            {
                TempData["Error"] = "Renewal title is required.";
                return RedirectToAction(nameof(Details), new { id = contractId });
            }

            int? currentUserId = GetCurrentUserId();

            // Handle optional new invoice upload
            if (invoiceFile != null && invoiceFile.Length > 0)
            {
                var invoiceFileName = Path.GetFileName(invoiceFile.FileName);
                var (relPath, physPath, fileSize) = await _fileStorage.SaveFileAsync(invoiceFile, "contracts");

                var invoiceAttachment = new ContractAttachment
                {
                    ContractId = contract.Id,
                    FileName = $"[Invoice] {invoiceFileName}",
                    FilePath = relPath,
                    FileType = invoiceFile.ContentType,
                    FileSize = fileSize,
                    UploadedById = currentUserId,
                    UploadedAt = ServiceCore.Helpers.CairoTime.Now
                };

                _db.ContractAttachments.Add(invoiceAttachment);
                await _db.SaveChangesAsync();

                renewal.InvoiceFileName = invoiceFileName;
                renewal.InvoiceFilePath = relPath;
                renewal.InvoiceFileSize = fileSize;
                renewal.AttachmentId = invoiceAttachment.Id;
            }

            renewal.Title = title.Trim();
            renewal.Details = details?.Trim();
            renewal.NewTotalCost = newTotalCost;
            renewal.NewStartDate = newStartDate;
            renewal.NewEndDate = newEndDate;
            renewal.NewRenewalDate = newRenewalDate;
            renewal.IsPaid = isPaid;

            if (isPaid)
            {
                var effectivePaidAmt = (paidAmount.HasValue && paidAmount.Value > 0) ? paidAmount.Value : newTotalCost;
                var effectivePaidDate = paidDate ?? ServiceCore.Helpers.CairoTime.Now;

                renewal.PaidAmount = effectivePaidAmt;
                renewal.PaidDate = effectivePaidDate;
                renewal.PaymentType = paymentType;
                renewal.PaidReference = paidReference;

                // Check if this is the latest renewal (the current active subscription)
                var latestRenewal = contract.Renewals.OrderByDescending(r => r.RenewedAt).FirstOrDefault();
                if (latestRenewal?.Id == renewal.Id)
                {
                    contract.Value = newTotalCost;
                    contract.StartDate = newStartDate;
                    contract.EndDate = newEndDate;
                    contract.RenewalDate = newRenewalDate ?? (newEndDate.AddDays(-30) > newStartDate ? newEndDate.AddDays(-30) : newEndDate);
                    contract.IsPaid = true;
                    contract.LastPaidAmount = effectivePaidAmt;
                    contract.LastPaidDate = effectivePaidDate;
                    contract.PaymentType = paymentType;
                    contract.PaidReference = paidReference;
                }

                // EDIT CURRENT PAYMENT - DO NOT INSERT NEW RECORD
                var existingPayment = contract.Payments.OrderByDescending(p => p.PaymentDate ?? p.DueDate).FirstOrDefault();
                if (existingPayment != null)
                {
                    existingPayment.Amount = effectivePaidAmt;
                    existingPayment.DueDate = effectivePaidDate;
                    existingPayment.PaymentDate = effectivePaidDate;
                    existingPayment.Status = "Paid";
                    existingPayment.Reference = !string.IsNullOrWhiteSpace(paidReference) ? paidReference : (!string.IsNullOrWhiteSpace(paymentType) ? $"{paymentType} - {title}" : $"Renewed Subscription - {title}");
                }
                else
                {
                    _db.ContractPayments.Add(new ContractPayment
                    {
                        ContractId = contract.Id,
                        Amount = effectivePaidAmt,
                        DueDate = effectivePaidDate,
                        PaymentDate = effectivePaidDate,
                        Status = "Paid",
                        Reference = !string.IsNullOrWhiteSpace(paidReference) ? paidReference : (!string.IsNullOrWhiteSpace(paymentType) ? $"{paymentType} - {title}" : $"Renewed Subscription - {title}")
                    });
                }
            }
            else
            {
                renewal.PaidAmount = 0;
                renewal.PaidDate = null;
                renewal.PaymentType = null;
                renewal.PaidReference = null;

                var latestRenewal = contract.Renewals.OrderByDescending(r => r.RenewedAt).FirstOrDefault();
                if (latestRenewal?.Id == renewal.Id)
                {
                    contract.IsPaid = false;
                    contract.LastPaidAmount = null;
                    contract.LastPaidDate = null;
                    contract.PaymentType = null;
                    contract.PaidReference = null;
                }

                var existingPayment = contract.Payments.OrderByDescending(p => p.PaymentDate ?? p.DueDate).FirstOrDefault();
                if (existingPayment != null)
                {
                    existingPayment.Status = "Pending";
                }
            }

            contract.UpdatedAt = ServiceCore.Helpers.CairoTime.Now;
            await LogHistory(contract.Id, "Renewal Updated", $"Updated subscription renewal '{title}': Cost {contract.Currency} {newTotalCost:N2}, Period {newStartDate:MMM dd, yyyy} to {newEndDate:MMM dd, yyyy}.");
            await _db.SaveChangesAsync();

            TempData["Success"] = $"Subscription renewal '{title}' updated successfully!";
            return RedirectToAction(nameof(Details), new { id = contractId });
        }

        // --- SET FINANCIAL PAID ---
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SetFinancialPaid(
            int contractId,
            string targetSubscription,
            decimal amount,
            DateTime? paidDate,
            string? reference,
            IFormFile? paidInvoiceFile,
            string? paymentType = null)
        {
            var contract = await _db.Contracts
                .Include(c => c.Renewals)
                .Include(c => c.Payments)
                .Include(c => c.Attachments)
                .Include(c => c.ExtraLimits)
                .FirstOrDefaultAsync(c => c.Id == contractId);

            if (contract == null) return NotFound();

            bool canEdit = await _permissionService.HasPermissionAsync(User, ServiceCore.Constants.Permissions.Contracts_Edit)
                || await _permissionService.HasPermissionAsync(User, ServiceCore.Constants.Permissions.Contracts_Manage)
                || User.IsInRole("Admin");

            if (!canEdit) return Forbid();

            int? currentUserId = GetCurrentUserId();
            var effectivePaidDate = paidDate ?? ServiceCore.Helpers.CairoTime.Now;

            // Handle optional invoice attachment
            ContractAttachment? invoiceAttachment = null;
            string? invoiceRelPath = null;
            long? invoiceSize = null;
            string? invoiceFileName = null;

            if (paidInvoiceFile != null && paidInvoiceFile.Length > 0)
            {
                invoiceFileName = Path.GetFileName(paidInvoiceFile.FileName);
                var (relPath, physPath, fileSize) = await _fileStorage.SaveFileAsync(paidInvoiceFile, "contracts");
                invoiceRelPath = relPath;
                invoiceSize = fileSize;

                invoiceAttachment = new ContractAttachment
                {
                    ContractId = contract.Id,
                    FileName = $"[Paid Invoice] {invoiceFileName}",
                    FilePath = relPath,
                    FileType = paidInvoiceFile.ContentType,
                    FileSize = fileSize,
                    UploadedById = currentUserId,
                    UploadedAt = ServiceCore.Helpers.CairoTime.Now
                };

                _db.ContractAttachments.Add(invoiceAttachment);
                await _db.SaveChangesAsync();
            }

            var latestRenewal = contract.Renewals.OrderByDescending(r => r.RenewedAt).FirstOrDefault();
            bool isCurrentTarget = string.Equals(targetSubscription, "current", StringComparison.OrdinalIgnoreCase)
                || (latestRenewal != null && string.Equals(targetSubscription, $"renewal_{latestRenewal.Id}", StringComparison.OrdinalIgnoreCase));

            if (isCurrentTarget)
            {
                // Current Subscription / Latest Renew
                contract.IsPaid = true;
                contract.LastPaidAmount = amount;
                contract.LastPaidDate = effectivePaidDate;
                contract.PaymentType = paymentType;
                contract.PaidReference = reference;
                contract.UpdatedAt = ServiceCore.Helpers.CairoTime.Now;

                if (latestRenewal != null)
                {
                    latestRenewal.IsPaid = true;
                    latestRenewal.PaidAmount = amount;
                    latestRenewal.PaidDate = effectivePaidDate;
                    latestRenewal.PaymentType = paymentType;
                    latestRenewal.PaidReference = reference;
                    if (invoiceAttachment != null)
                    {
                        latestRenewal.InvoiceFileName = invoiceFileName;
                        latestRenewal.InvoiceFilePath = invoiceRelPath;
                        latestRenewal.InvoiceFileSize = invoiceSize;
                        latestRenewal.AttachmentId = invoiceAttachment.Id;
                    }
                }

                // EDIT CURRENT PAYMENT - DO NOT INSERT NEW RECORD
                var existingPayment = contract.Payments.OrderByDescending(p => p.PaymentDate ?? p.DueDate).FirstOrDefault();
                if (existingPayment != null)
                {
                    existingPayment.Status = "Paid";
                    existingPayment.Amount = amount;
                    existingPayment.PaymentDate = effectivePaidDate;
                    existingPayment.DueDate = effectivePaidDate;
                    existingPayment.Reference = !string.IsNullOrWhiteSpace(reference) ? reference : (paymentType ?? "Paid Subscription");
                }
                else
                {
                    _db.ContractPayments.Add(new ContractPayment
                    {
                        ContractId = contract.Id,
                        Amount = amount,
                        DueDate = effectivePaidDate,
                        PaymentDate = effectivePaidDate,
                        Status = "Paid",
                        Reference = !string.IsNullOrWhiteSpace(reference) ? reference : (paymentType ?? "Paid Subscription")
                    });
                }

                var invMsg = invoiceFileName != null ? $" Invoice: {invoiceFileName}." : "";
                var pTypeMsg = !string.IsNullOrWhiteSpace(paymentType) ? $" via {paymentType}" : "";
                await LogHistory(contract.Id, "Financial Paid Recorded",
                    $"Current subscription marked as Paid: {contract.Currency} {amount:N2} on {effectivePaidDate:yyyy-MM-dd}{pTypeMsg}. Ref: {reference}.{invMsg}");

                TempData["Success"] = $"Financial paid successfully recorded for current subscription ({contract.Currency} {amount:N2})!";
            }
            else if (targetSubscription.StartsWith("renewal_", StringComparison.OrdinalIgnoreCase))
            {
                int renewalId = int.Parse(targetSubscription.Replace("renewal_", ""));
                var renewal = contract.Renewals.FirstOrDefault(r => r.Id == renewalId);
                if (renewal == null) return NotFound("Renewal record not found.");

                renewal.IsPaid = true;
                renewal.PaidAmount = amount;
                renewal.PaidDate = effectivePaidDate;
                renewal.PaidReference = reference;
                renewal.PaymentType = paymentType;

                if (invoiceAttachment != null)
                {
                    renewal.InvoiceFileName = invoiceFileName;
                    renewal.InvoiceFilePath = invoiceRelPath;
                    renewal.InvoiceFileSize = invoiceSize;
                    renewal.AttachmentId = invoiceAttachment.Id;
                }

                var invMsg = invoiceFileName != null ? $" Invoice: {invoiceFileName}." : "";
                var pTypeMsg = !string.IsNullOrWhiteSpace(paymentType) ? $" via {paymentType}" : "";
                await LogHistory(contract.Id, "Old Paid Invoice Logged",
                    $"Old subscription '{renewal.Title}' marked as Paid: {renewal.Currency} {amount:N2} on {effectivePaidDate:yyyy-MM-dd}{pTypeMsg}. Ref: {reference}.{invMsg}");

                TempData["Success"] = $"Old subscription '{renewal.Title}' marked as Paid and invoice logged successfully!";
            }
            else if (string.Equals(targetSubscription, "initial", StringComparison.OrdinalIgnoreCase))
            {
                var invMsg = invoiceFileName != null ? $" Invoice: {invoiceFileName}." : "";
                var pTypeMsg = !string.IsNullOrWhiteSpace(paymentType) ? $" via {paymentType}" : "";
                await LogHistory(contract.Id, "Initial Subscription Paid Logged",
                    $"Initial registration marked as Paid: {contract.Currency} {amount:N2} on {effectivePaidDate:yyyy-MM-dd}{pTypeMsg}. Ref: {reference}.{invMsg}");

                TempData["Success"] = $"Initial subscription marked as Paid and invoice logged successfully!";
            }
            else if (targetSubscription.StartsWith("extralimit_", StringComparison.OrdinalIgnoreCase))
            {
                int extraLimitId = int.Parse(targetSubscription.Replace("extralimit_", ""));
                var extraLimit = contract.ExtraLimits.FirstOrDefault(el => el.Id == extraLimitId);
                if (extraLimit == null) return NotFound("Extra limit record not found.");

                extraLimit.IsPaid = true;
                extraLimit.PaidAmount = amount;
                extraLimit.PaidDate = effectivePaidDate;
                extraLimit.PaymentType = paymentType;
                extraLimit.PaidReference = reference;

                if (invoiceAttachment != null)
                {
                    extraLimit.InvoiceFileName = invoiceFileName;
                    extraLimit.InvoiceFilePath = invoiceRelPath;
                    extraLimit.InvoiceFileSize = invoiceSize;
                    extraLimit.AttachmentId = invoiceAttachment.Id;
                }

                // Add to ContractPayments ledger so it appears in unified transactions
                _db.ContractPayments.Add(new ContractPayment
                {
                    ContractId = contract.Id,
                    Amount = amount,
                    DueDate = effectivePaidDate,
                    PaymentDate = effectivePaidDate,
                    Status = "Paid",
                    Reference = !string.IsNullOrWhiteSpace(reference)
                        ? $"{reference} (Extra Limit: {extraLimit.Title})"
                        : $"Extra Limit: {extraLimit.Title} ({paymentType ?? "Paid"})"
                });

                var invMsg = invoiceFileName != null ? $" Invoice: {invoiceFileName}." : "";
                var pTypeMsg = !string.IsNullOrWhiteSpace(paymentType) ? $" via {paymentType}" : "";
                await LogHistory(contract.Id, "Extra Limit Paid Recorded",
                    $"Extra limit '{extraLimit.Title}' marked as Paid: {extraLimit.Currency} {amount:N2} on {effectivePaidDate:yyyy-MM-dd}{pTypeMsg}. Ref: {reference}.{invMsg}");

                TempData["Success"] = $"Extra limit '{extraLimit.Title}' ({extraLimit.Currency} {amount:N2}) marked as Paid and invoice logged successfully!";
            }

            await _db.SaveChangesAsync();
            return RedirectToAction(nameof(Details), new { id = contractId });
        }

        // --- CANCEL SUBSCRIPTION ---
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CancelSubscription(int contractId, string? reason = null)
        {
            var contract = await _db.Contracts.FirstOrDefaultAsync(c => c.Id == contractId);
            if (contract == null) return NotFound();

            bool canEdit = await _permissionService.HasPermissionAsync(User, ServiceCore.Constants.Permissions.Contracts_Edit)
                || await _permissionService.HasPermissionAsync(User, ServiceCore.Constants.Permissions.Contracts_Manage)
                || User.IsInRole("Admin");

            if (!canEdit) return Forbid();

            contract.Status = "Cancelled";
            contract.UpdatedAt = ServiceCore.Helpers.CairoTime.Now;

            var historyNote = string.IsNullOrWhiteSpace(reason)
                ? "Subscription cancelled and moved to Expired / Stopped."
                : $"Subscription cancelled and moved to Expired / Stopped. Reason: {reason.Trim()}";

            await LogHistory(contract.Id, "Subscription Cancelled", historyNote);
            await _db.SaveChangesAsync();

            TempData["Success"] = $"Subscription '{contract.Name}' has been cancelled and moved to Expired / Stopped.";
            return RedirectToAction(nameof(ExpiredStopped));
        }

        // --- EXTRA LIMITS PAGE ---
        [HttpGet]
        public async Task<IActionResult> ExtraLimit(int? contractId)
        {
            var userIdString = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            var userId = int.TryParse(userIdString, out int id) ? id : 0;
            var currentUser = _db.Users.AsNoTracking().FirstOrDefault(u => u.Id == userId);
            int? userLocationId = HttpContext.ResolveEffectiveLocationId(currentUser?.LocationId);

            var query = _db.Contracts
                .Include(c => c.Vendor)
                .Include(c => c.ContractType)
                .Include(c => c.Renewals.OrderByDescending(r => r.RenewedAt))
                .Include(c => c.ExtraLimits.OrderByDescending(el => el.DateAdded))
                    .ThenInclude(el => el.Attachment)
                .Include(c => c.ExtraLimits.OrderByDescending(el => el.DateAdded))
                    .ThenInclude(el => el.ContractRenewal)
                .AsQueryable();

            if (userLocationId.HasValue)
                query = query.Where(c => c.LocationId == null || c.LocationId == userLocationId.Value);

            var allContracts = await query.OrderBy(c => c.Name).ToListAsync();
            ViewBag.AllContracts = allContracts;

            Contract? selectedContract = null;
            if (contractId.HasValue && contractId.Value > 0)
            {
                selectedContract = allContracts.FirstOrDefault(c => c.Id == contractId.Value);
            }
            if (selectedContract == null && allContracts.Any())
            {
                selectedContract = allContracts.First();
            }

            var rates = await _currencyService.GetRatesRelativeToEgpAsync();
            ViewBag.Rates = rates;

            return View(selectedContract);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddExtraLimit(
            int contractId,
            string targetSubscription,
            string title,
            decimal price,
            DateTime? dateAdded,
            string? details,
            IFormFile? invoiceFile,
            bool isPaid = false,
            decimal? paidAmount = null,
            DateTime? paidDate = null,
            string? paymentType = null,
            string? paidReference = null)
        {
            var contract = await _db.Contracts
                .Include(c => c.Renewals)
                .Include(c => c.ExtraLimits)
                .FirstOrDefaultAsync(c => c.Id == contractId);

            if (contract == null) return NotFound();

            bool canEdit = await _permissionService.HasPermissionAsync(User, ServiceCore.Constants.Permissions.Contracts_Edit)
                || await _permissionService.HasPermissionAsync(User, ServiceCore.Constants.Permissions.Contracts_Manage)
                || User.IsInRole("Admin");

            if (!canEdit) return Forbid();

            if (string.IsNullOrWhiteSpace(title))
            {
                TempData["Error"] = "Extra limit title is required.";
                return RedirectToAction(nameof(ExtraLimit), new { contractId });
            }

            if (price <= 0)
            {
                TempData["Error"] = "Extra limit cost must be greater than zero.";
                return RedirectToAction(nameof(ExtraLimit), new { contractId });
            }

            int? currentUserId = GetCurrentUserId();
            var effectiveDate = dateAdded ?? ServiceCore.Helpers.CairoTime.Now;

            // Handle optional invoice attachment
            ContractAttachment? invoiceAttachment = null;
            string? invoiceRelPath = null;
            long? invoiceSize = null;
            string? invoiceFileName = null;

            if (invoiceFile != null && invoiceFile.Length > 0)
            {
                invoiceFileName = Path.GetFileName(invoiceFile.FileName);
                var (relPath, physPath, fileSize) = await _fileStorage.SaveFileAsync(invoiceFile, "contracts");
                invoiceRelPath = relPath;
                invoiceSize = fileSize;

                invoiceAttachment = new ContractAttachment
                {
                    ContractId = contract.Id,
                    FileName = $"[Extra Limit Invoice] {invoiceFileName}",
                    FilePath = relPath,
                    FileType = invoiceFile.ContentType,
                    FileSize = fileSize,
                    UploadedById = currentUserId,
                    UploadedAt = ServiceCore.Helpers.CairoTime.Now
                };

                _db.ContractAttachments.Add(invoiceAttachment);
                await _db.SaveChangesAsync();
            }

            var extraLimit = new ContractExtraLimit
            {
                ContractId = contract.Id,
                Title = title.Trim(),
                Details = details?.Trim(),
                Price = price,
                Currency = contract.Currency ?? "EGP",
                DateAdded = effectiveDate,
                InvoiceFileName = invoiceFileName,
                InvoiceFilePath = invoiceRelPath,
                InvoiceFileSize = invoiceSize,
                AttachmentId = invoiceAttachment?.Id,
                IsPaid = isPaid,
                PaidAmount = isPaid ? (paidAmount ?? price) : null,
                PaidDate = isPaid ? (paidDate ?? effectiveDate) : null,
                PaymentType = isPaid ? paymentType : null,
                PaidReference = isPaid ? paidReference : null,
                CreatedById = currentUserId
            };

            if (isPaid)
            {
                _db.ContractPayments.Add(new ContractPayment
                {
                    ContractId = contract.Id,
                    Amount = extraLimit.PaidAmount ?? price,
                    DueDate = extraLimit.PaidDate ?? effectiveDate,
                    PaymentDate = extraLimit.PaidDate ?? effectiveDate,
                    Status = "Paid",
                    Reference = !string.IsNullOrWhiteSpace(paidReference)
                        ? $"{paidReference} (Extra Limit: {title})"
                        : $"Extra Limit: {title} ({paymentType ?? "Paid"})"
                });
            }

            var latestRenewal = contract.Renewals.OrderByDescending(r => r.RenewedAt).FirstOrDefault();
            bool isCurrent = string.Equals(targetSubscription, "current", StringComparison.OrdinalIgnoreCase)
                || (latestRenewal != null && string.Equals(targetSubscription, $"renewal_{latestRenewal.Id}", StringComparison.OrdinalIgnoreCase));

            if (isCurrent)
            {
                extraLimit.ContractRenewalId = null;
                contract.CanPurchaseExtraSubscription = true;
                contract.ExtraSubscriptionPrice += price;
                var note = $"[{effectiveDate:dd/MM/yyyy}] {title}: {contract.Currency} {price:N2}";
                contract.ExtraSubscriptionDetails = string.IsNullOrWhiteSpace(contract.ExtraSubscriptionDetails)
                    ? note
                    : $"{contract.ExtraSubscriptionDetails}\n{note}";
                contract.UpdatedAt = ServiceCore.Helpers.CairoTime.Now;

                var invMsg = invoiceFileName != null ? $" Invoice: {invoiceFileName}." : "";
                await LogHistory(contract.Id, "Extra Limit Added to Current Subscription",
                    $"Added '{title}' for {contract.Currency} {price:N2}. Updated Extra Subscription Total: {contract.Currency} {contract.ExtraSubscriptionPrice:N2}. Reflected in Dashboard Total Active Value.{invMsg}");

                TempData["Success"] = $"Extra limit '{title}' ({contract.Currency} {price:N2}) added to current subscription and reflected in dashboard active value!";
            }
            else if (targetSubscription.StartsWith("renewal_", StringComparison.OrdinalIgnoreCase))
            {
                int renewalId = int.Parse(targetSubscription.Replace("renewal_", ""));
                var renewal = contract.Renewals.FirstOrDefault(r => r.Id == renewalId);
                if (renewal == null) return NotFound("Renewal record not found.");

                extraLimit.ContractRenewalId = renewal.Id;
                renewal.NewTotalCost += price;
                var note = $"[Extra Limit {effectiveDate:dd/MM/yyyy}] {title}: {renewal.Currency} {price:N2}";
                renewal.Details = string.IsNullOrWhiteSpace(renewal.Details)
                    ? note
                    : $"{renewal.Details}\n{note}";

                var invMsg = invoiceFileName != null ? $" Invoice: {invoiceFileName}." : "";
                await LogHistory(contract.Id, "Extra Limit Added to Old Subscription",
                    $"Added '{title}' for {renewal.Currency} {price:N2} to subscription '{renewal.Title}'. Updated Old Subscription Total Cost: {renewal.Currency} {renewal.NewTotalCost:N2}.{invMsg}");

                TempData["Success"] = $"Extra limit '{title}' ({renewal.Currency} {price:N2}) added to old subscription '{renewal.Title}'. Invoice subscription cost updated!";
            }
            else if (string.Equals(targetSubscription, "initial", StringComparison.OrdinalIgnoreCase))
            {
                var firstRenewal = contract.Renewals.OrderBy(r => r.RenewedAt).FirstOrDefault();
                extraLimit.ContractRenewalId = firstRenewal?.Id;
                var invMsg = invoiceFileName != null ? $" Invoice: {invoiceFileName}." : "";
                await LogHistory(contract.Id, "Extra Limit Added to Initial Subscription",
                    $"Added '{title}' for {contract.Currency} {price:N2} to initial registration.{invMsg}");

                TempData["Success"] = $"Extra limit '{title}' ({contract.Currency} {price:N2}) added to initial registration!";
            }

            _db.ContractExtraLimits.Add(extraLimit);
            await _db.SaveChangesAsync();

            return RedirectToAction(nameof(Details), new { id = contractId });
        }

        // --- EDIT EXTRA LIMIT ---
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditExtraLimit(
            int extraLimitId,
            int contractId,
            string title,
            decimal price,
            DateTime? dateAdded,
            string? details,
            IFormFile? invoiceFile,
            bool isPaid = false,
            decimal? paidAmount = null,
            DateTime? paidDate = null,
            string? paymentType = null,
            string? paidReference = null)
        {
            var contract = await _db.Contracts
                .Include(c => c.Renewals)
                .Include(c => c.ExtraLimits)
                .Include(c => c.Attachments)
                .FirstOrDefaultAsync(c => c.Id == contractId);

            if (contract == null) return NotFound();

            bool canEdit = await _permissionService.HasPermissionAsync(User, ServiceCore.Constants.Permissions.Contracts_Edit)
                || await _permissionService.HasPermissionAsync(User, ServiceCore.Constants.Permissions.Contracts_Manage)
                || User.IsInRole("Admin");

            if (!canEdit) return Forbid();

            var extraLimit = contract.ExtraLimits.FirstOrDefault(el => el.Id == extraLimitId);
            if (extraLimit == null) return NotFound("Extra limit record not found.");

            if (string.IsNullOrWhiteSpace(title))
            {
                TempData["Error"] = "Title is required.";
                return RedirectToAction(nameof(Details), new { id = contractId });
            }

            int? currentUserId = GetCurrentUserId();
            var oldPrice = extraLimit.Price;
            var priceDiff = price - oldPrice;
            var effectiveDate = dateAdded ?? extraLimit.DateAdded;

            // Handle new invoice upload
            if (invoiceFile != null && invoiceFile.Length > 0)
            {
                var invoiceFileName = Path.GetFileName(invoiceFile.FileName);
                var (relPath, physPath, fileSize) = await _fileStorage.SaveFileAsync(invoiceFile, "contracts");

                var invoiceAttachment = new ContractAttachment
                {
                    ContractId = contract.Id,
                    FileName = $"[Extra Limit Invoice] {invoiceFileName}",
                    FilePath = relPath,
                    FileType = invoiceFile.ContentType,
                    FileSize = fileSize,
                    UploadedById = currentUserId,
                    UploadedAt = ServiceCore.Helpers.CairoTime.Now
                };

                _db.ContractAttachments.Add(invoiceAttachment);
                await _db.SaveChangesAsync();

                extraLimit.InvoiceFileName = invoiceFileName;
                extraLimit.InvoiceFilePath = relPath;
                extraLimit.InvoiceFileSize = fileSize;
                extraLimit.AttachmentId = invoiceAttachment.Id;
            }

            extraLimit.Title = title.Trim();
            extraLimit.Details = details?.Trim();
            extraLimit.Price = price;
            extraLimit.DateAdded = effectiveDate;
            extraLimit.IsPaid = isPaid;
            extraLimit.PaidAmount = isPaid ? (paidAmount ?? price) : null;
            extraLimit.PaidDate = isPaid ? (paidDate ?? extraLimit.DateAdded) : null;
            extraLimit.PaymentType = isPaid ? paymentType : null;
            extraLimit.PaidReference = isPaid ? paidReference : null;

            // Adjust parent (contract or renewal) totals by price difference
            if (priceDiff != 0)
            {
                if (extraLimit.ContractRenewalId == null)
                {
                    contract.ExtraSubscriptionPrice += priceDiff;
                    contract.UpdatedAt = ServiceCore.Helpers.CairoTime.Now;
                }
                else
                {
                    var renewal = contract.Renewals.FirstOrDefault(r => r.Id == extraLimit.ContractRenewalId);
                    if (renewal != null)
                        renewal.NewTotalCost += priceDiff;
                }
            }

            await LogHistory(contract.Id, "Extra Limit Updated",
                $"Updated extra limit '{title}': {contract.Currency} {oldPrice:N2} -> {contract.Currency} {price:N2}.");
            await _db.SaveChangesAsync();

            TempData["Success"] = $"Extra limit '{title}' updated successfully!";
            return RedirectToAction(nameof(Details), new { id = contractId });
        }

        public async Task<IActionResult> Create()
        {
            await LoadDropdowns();
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Contract contract)
        {
            if (ModelState.IsValid)
            {
                // Auto-set LocationId if not provided
                if (contract.LocationId == null || contract.LocationId == 0)
                {
                    var uid = int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier)!, out int id) ? id : 0;
                    var currentUser = _db.Users.AsNoTracking().FirstOrDefault(u => u.Id == uid);
                    contract.LocationId = HttpContext.ResolveEffectiveLocationId(currentUser?.LocationId);
                }

                contract.CreatedAt = ServiceCore.Helpers.CairoTime.Now;
                contract.Status = "Draft";
                contract.CreatedById = GetCurrentUserId();

                // Ensure paid fields are consistent
                if (contract.IsPaid)
                {
                    contract.LastPaidAmount ??= contract.TotalValue;
                    contract.LastPaidDate ??= ServiceCore.Helpers.CairoTime.Now;
                }

                _db.Add(contract);
                await _db.SaveChangesAsync();

                // If IsPaid on creation, also add a ContractPayment record
                if (contract.IsPaid)
                {
                    _db.ContractPayments.Add(new ContractPayment
                    {
                        ContractId = contract.Id,
                        Amount = contract.LastPaidAmount ?? contract.TotalValue,
                        DueDate = contract.LastPaidDate ?? ServiceCore.Helpers.CairoTime.Now,
                        PaymentDate = contract.LastPaidDate ?? ServiceCore.Helpers.CairoTime.Now,
                        Status = "Paid",
                        Reference = !string.IsNullOrWhiteSpace(contract.PaidReference) ? contract.PaidReference : (!string.IsNullOrWhiteSpace(contract.PaymentType) ? $"{contract.PaymentType} - Initial Payment" : "Initial Payment")
                    });
                    await _db.SaveChangesAsync();
                }

                await LogHistory(contract.Id, "Created", "Contract created as Draft");
                return RedirectToAction(nameof(Details), new { id = contract.Id });
            }

            await LoadDropdowns();
            return View(contract);
        }

        public async Task<IActionResult> Edit(int id)
        {
            var contract = await _db.Contracts.FindAsync(id);
            if (contract == null) return NotFound();

            await LoadDropdowns();
            return View(contract);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(Contract contract)
        {
            if (ModelState.IsValid)
            {
                contract.UpdatedAt = ServiceCore.Helpers.CairoTime.Now;

                // Ensure paid fields are consistent when IsPaid is set
                if (contract.IsPaid)
                {
                    contract.LastPaidAmount ??= contract.TotalValue;
                    contract.LastPaidDate ??= ServiceCore.Helpers.CairoTime.Now;
                }

                _db.Update(contract);

                // If IsPaid and no existing paid payment for this contract, add one
                if (contract.IsPaid)
                {
                    var hasPaidPayment = await _db.ContractPayments
                        .AnyAsync(p => p.ContractId == contract.Id && p.Status == "Paid");

                    if (!hasPaidPayment)
                    {
                        _db.ContractPayments.Add(new ContractPayment
                        {
                            ContractId = contract.Id,
                            Amount = contract.LastPaidAmount ?? contract.TotalValue,
                            DueDate = contract.LastPaidDate ?? ServiceCore.Helpers.CairoTime.Now,
                            PaymentDate = contract.LastPaidDate ?? ServiceCore.Helpers.CairoTime.Now,
                            Status = "Paid",
                            Reference = !string.IsNullOrWhiteSpace(contract.PaidReference) ? contract.PaidReference : (!string.IsNullOrWhiteSpace(contract.PaymentType) ? $"{contract.PaymentType} - Payment" : "Payment")
                        });
                    }
                }

                await _db.SaveChangesAsync();

                await LogHistory(contract.Id, "Updated", "Contract details modified");
                return RedirectToAction(nameof(Details), new { id = contract.Id });
            }

            await LoadDropdowns();
            return View(contract);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SubmitForApproval(int id)
        {
            var contract = await _db.Contracts.FindAsync(id);
            if (contract == null) return NotFound();

            if (contract.Status == "Draft")
            {
                contract.Status = "Pending Approval";
                await _db.SaveChangesAsync();

                await LogHistory(contract.Id, "Submitted", "Contract submitted for internal approval");
            }

            return RedirectToAction(nameof(Details), new { id });
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Approve(int id, string? comments)
        {
            var contract = await _db.Contracts.FindAsync(id);
            if (contract == null) return NotFound();

            contract.Status = "Active";
            contract.UpdatedAt = ServiceCore.Helpers.CairoTime.Now;
            await _db.SaveChangesAsync();

            _db.ContractApprovals.Add(new ContractApproval
            {
                ContractId = id,
                ApproverId = GetCurrentUserId() ?? 0,
                Status = "Approved",
                Comments = comments,
                DecisionDate = ServiceCore.Helpers.CairoTime.Now
            });

            await LogHistory(id, "Approved", "Contract approved and set to Active status");
            return RedirectToAction(nameof(Details), new { id });
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Reject(int id, string? comments)
        {
            var contract = await _db.Contracts.FindAsync(id);
            if (contract == null) return NotFound();

            contract.Status = "Draft";
            contract.UpdatedAt = ServiceCore.Helpers.CairoTime.Now;
            await _db.SaveChangesAsync();

            _db.ContractApprovals.Add(new ContractApproval
            {
                ContractId = id,
                ApproverId = GetCurrentUserId() ?? 0,
                Status = "Rejected",
                Comments = comments,
                DecisionDate = ServiceCore.Helpers.CairoTime.Now
            });

            await LogHistory(id, "Rejected", $"Contract rejected. Reason: {comments}");
            return RedirectToAction(nameof(Details), new { id });
        }

        // --- ADVANCED CONTRACTS REPORT ---
        public async Task<IActionResult> Reports(DateTime? fromDate, DateTime? toDate, string? status, int? contractTypeId, int? vendorId, string? txStatus = null)
        {
            var userIdString = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            var userId = int.TryParse(userIdString, out int id) ? id : 0;
            var currentUser = _db.Users.AsNoTracking().FirstOrDefault(u => u.Id == userId);
            int? userLocationId = HttpContext.ResolveEffectiveLocationId(currentUser?.LocationId);

            var query = _db.Contracts
                .Include(c => c.Vendor)
                .Include(c => c.ContractType)
                .Include(c => c.Payments)
                .Include(c => c.Renewals)
                .Include(c => c.ExtraLimits)
                .Include(c => c.Attachments)
                .AsQueryable();

            if (userLocationId.HasValue)
                query = query.Where(c => c.LocationId == null || c.LocationId == userLocationId.Value);

            // Filter by date range (overlapping active periods or start/end within range)
            if (fromDate.HasValue)
                query = query.Where(c => c.EndDate >= fromDate.Value.Date);
            if (toDate.HasValue)
                query = query.Where(c => c.StartDate <= toDate.Value.Date.AddDays(1).AddTicks(-1));

            // Status filter
            if (!string.IsNullOrWhiteSpace(status))
            {
                if (status == "Expiring Soon")
                {
                    var now = ServiceCore.Helpers.CairoTime.Now;
                    query = query.Where(c => c.Status == "Active" && c.EndDate <= now.AddDays(30) && c.EndDate >= now);
                }
                else
                {
                    query = query.Where(c => c.Status == status);
                }
            }

            // Contract Type filter
            if (contractTypeId.HasValue && contractTypeId.Value > 0)
                query = query.Where(c => c.ContractTypeId == contractTypeId.Value);

            // Vendor filter
            if (vendorId.HasValue && vendorId.Value > 0)
                query = query.Where(c => c.VendorId == vendorId.Value);

            var contracts = await query
                .OrderBy(c => c.StartDate)
                .ThenBy(c => c.Name)
                .ToListAsync();

            // Auto-align contracts having renewals to active renewal values:
            bool needSaveReports = false;
            foreach (var c in contracts)
            {
                var latestRn = c.Renewals?.OrderByDescending(r => r.RenewedAt).FirstOrDefault();
                if (latestRn != null)
                {
                    if (c.Value != latestRn.NewTotalCost)
                    {
                        c.Value = latestRn.NewTotalCost;
                        needSaveReports = true;
                    }
                    var currentExtra = c.ExtraLimits?.Where(el => el.ContractRenewalId == null).Sum(el => el.Price) ?? 0m;
                    if (c.ExtraSubscriptionPrice != currentExtra)
                    {
                        c.ExtraSubscriptionPrice = currentExtra;
                        needSaveReports = true;
                    }
                    if (latestRn.IsPaid && (!c.IsPaid || c.LastPaidAmount != (latestRn.PaidAmount > 0 ? latestRn.PaidAmount : latestRn.NewTotalCost)))
                    {
                        c.IsPaid = true;
                        c.LastPaidAmount = latestRn.PaidAmount > 0 ? latestRn.PaidAmount : latestRn.NewTotalCost;
                        c.LastPaidDate = latestRn.PaidDate ?? latestRn.RenewedAt;
                        c.PaymentType = latestRn.PaymentType;
                        needSaveReports = true;
                    }
                }
            }
            if (needSaveReports)
            {
                await _db.SaveChangesAsync();
            }

            var rates = await _currencyService.GetRatesRelativeToEgpAsync();

            decimal totalReportValueEgp = contracts.Sum(c =>
            {
                var latestRn = c.Renewals?.OrderByDescending(r => r.RenewedAt).FirstOrDefault();
                decimal baseCost = latestRn != null ? latestRn.NewTotalCost : c.Value;
                decimal extraCost = c.ExtraLimits?.Where(el => el.ContractRenewalId == null).Sum(el => el.Price) ?? c.ExtraSubscriptionPrice;
                decimal contractVal = baseCost + extraCost;
                return contractVal * (rates.TryGetValue(c.Currency ?? "EGP", out var r) ? r : 1m);
            });

            decimal totalPaymentsEgp = contracts
                .Where(c => c.Payments != null && c.Payments.Any())
                .Sum(c => c.Payments.Sum(p => p.Amount) * (rates.TryGetValue(c.Currency ?? "EGP", out var r) ? r : 1m));

            decimal paidPaymentsEgp = contracts.Sum(c =>
            {
                decimal paid = GetContractPaidAmount(c);
                return paid * (rates.TryGetValue(c.Currency ?? "EGP", out var r) ? r : 1m);
            });

            decimal pendingPaymentsEgp = contracts
                .Where(c => c.Payments != null && c.Payments.Any())
                .Sum(c => c.Payments.Where(p => p.Status != "Paid").Sum(p => p.Amount) * (rates.TryGetValue(c.Currency ?? "EGP", out var r) ? r : 1m));

            var paymentTransactions = BuildPaymentTransactions(contracts, rates, fromDate, toDate, txStatus);

            ViewBag.FromDate = fromDate?.ToString("yyyy-MM-dd");
            ViewBag.ToDate = toDate?.ToString("yyyy-MM-dd");
            ViewBag.Status = status;
            ViewBag.TxStatus = txStatus;
            ViewBag.ContractTypeId = contractTypeId;
            ViewBag.VendorId = vendorId;
            ViewBag.Vendors = await _db.Vendors.OrderBy(v => v.Name).ToListAsync();
            ViewBag.ContractTypes = await _db.ContractTypes.OrderBy(t => t.Name).ToListAsync();
            ViewBag.TotalReportValueEgp = totalReportValueEgp;
            ViewBag.TotalPaymentsEgp = totalPaymentsEgp;
            ViewBag.PaidPaymentsEgp = paidPaymentsEgp;
            ViewBag.PendingPaymentsEgp = pendingPaymentsEgp;
            ViewBag.ActiveCount = contracts.Count(c => c.Status == "Active");
            ViewBag.ExpiredCount = contracts.Count(c => c.Status == "Expired" || c.Status == "Terminated");
            ViewBag.Rates = rates;

            ViewBag.PaymentTransactions = paymentTransactions;
            ViewBag.TxTotalCount = paymentTransactions.Count;
            ViewBag.TxPaidCount = paymentTransactions.Count(t => t.Status == "Paid");
            ViewBag.TxPendingCount = paymentTransactions.Count(t => t.Status != "Paid");
            ViewBag.TxTotalEgp = paymentTransactions.Sum(t => t.EgpAmount);
            ViewBag.TxPaidEgp = paymentTransactions.Where(t => t.Status == "Paid").Sum(t => t.EgpAmount);
            ViewBag.TxPendingEgp = paymentTransactions.Where(t => t.Status != "Paid").Sum(t => t.EgpAmount);

            return View(contracts);
        }

        // Alias for Report (singular)
        public Task<IActionResult> Report(DateTime? fromDate, DateTime? toDate, string? status, int? contractTypeId, int? vendorId, string? txStatus = null)
            => Reports(fromDate, toDate, status, contractTypeId, vendorId, txStatus);

        // --- EXCEL EXPORT ---
        [HttpGet]
        public async Task<IActionResult> ExportReportExcel(DateTime? fromDate, DateTime? toDate, string? status, int? contractTypeId, int? vendorId, string? txStatus = null)
        {
            var userIdString = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            var userId = int.TryParse(userIdString, out int id) ? id : 0;
            var currentUser = _db.Users.AsNoTracking().FirstOrDefault(u => u.Id == userId);
            int? userLocationId = HttpContext.ResolveEffectiveLocationId(currentUser?.LocationId);

            var query = _db.Contracts
                .Include(c => c.Vendor)
                .Include(c => c.ContractType)
                .Include(c => c.Payments)
                .Include(c => c.Renewals)
                .Include(c => c.ExtraLimits)
                .Include(c => c.Attachments)
                .AsQueryable();

            if (userLocationId.HasValue)
                query = query.Where(c => c.LocationId == null || c.LocationId == userLocationId.Value);

            if (fromDate.HasValue)
                query = query.Where(c => c.EndDate >= fromDate.Value.Date);
            if (toDate.HasValue)
                query = query.Where(c => c.StartDate <= toDate.Value.Date.AddDays(1).AddTicks(-1));

            if (!string.IsNullOrWhiteSpace(status))
            {
                if (status == "Expiring Soon")
                {
                    var now = ServiceCore.Helpers.CairoTime.Now;
                    query = query.Where(c => c.Status == "Active" && c.EndDate <= now.AddDays(30) && c.EndDate >= now);
                }
                else
                {
                    query = query.Where(c => c.Status == status);
                }
            }

            if (contractTypeId.HasValue && contractTypeId.Value > 0)
                query = query.Where(c => c.ContractTypeId == contractTypeId.Value);

            if (vendorId.HasValue && vendorId.Value > 0)
                query = query.Where(c => c.VendorId == vendorId.Value);

            var contracts = await query.OrderBy(c => c.StartDate).ToListAsync();
            var rates = await _currencyService.GetRatesRelativeToEgpAsync();

            var sb = new System.Text.StringBuilder();
            sb.AppendLine("No.,Type,Contract Name,Contract Number,Vendor,Currency,Value,Extra Subscription Price,Total Value,EGP Equivalent,Date Start,Date End,Duration Days,Status,Current Payments,Paid Payments,Pending Payments,Last Paid Date,Payment Terms,SLA Details");

            string Escape(string? input) => $"\"{(input ?? "").Replace("\"", "\"\"")}\"";

            int index = 1;
            decimal grandTotalEgp = 0;
            decimal grandTotalPayments = 0;
            decimal grandTotalPaid = 0;

            foreach (var c in contracts)
            {
                var rate = rates.TryGetValue(c.Currency ?? "EGP", out var r) ? r : 1m;
                var latestRn = c.Renewals?.OrderByDescending(rn => rn.RenewedAt).FirstOrDefault();
                decimal baseVal = latestRn != null ? latestRn.NewTotalCost : c.Value;
                decimal extraVal = c.ExtraLimits?.Where(el => el.ContractRenewalId == null).Sum(el => el.Price) ?? c.ExtraSubscriptionPrice;
                decimal totalContractVal = latestRn != null ? (baseVal + extraVal) : c.TotalValue;
                var egpValue = totalContractVal * rate;
                grandTotalEgp += egpValue;

                decimal paymentsTotal = c.Payments?.Sum(p => p.Amount) ?? 0m;
                decimal paidTotal = GetContractPaidAmount(c);
                var paidDate = GetContractPaidDate(c);
                decimal pendingTotal = paymentsTotal > paidTotal ? paymentsTotal - paidTotal : 0m;
                grandTotalPayments += paymentsTotal * rate;
                grandTotalPaid += paidTotal * rate;

                var durationDays = (c.EndDate - c.StartDate).Days;

                sb.AppendLine(string.Join(",",
                    index++,
                    Escape(c.ContractType?.Name ?? "General"),
                    Escape(c.Name),
                    Escape(c.Number ?? "N/A"),
                    Escape(c.Vendor?.Name ?? "N/A"),
                    Escape(c.Currency),
                    baseVal.ToString("F2", System.Globalization.CultureInfo.InvariantCulture),
                    extraVal.ToString("F2", System.Globalization.CultureInfo.InvariantCulture),
                    totalContractVal.ToString("F2", System.Globalization.CultureInfo.InvariantCulture),
                    egpValue.ToString("F2", System.Globalization.CultureInfo.InvariantCulture),
                    c.StartDate.ToString("yyyy-MM-dd"),
                    c.EndDate.ToString("yyyy-MM-dd"),
                    durationDays,
                    Escape(c.Status),
                    paymentsTotal.ToString("F2", System.Globalization.CultureInfo.InvariantCulture),
                    paidTotal.ToString("F2", System.Globalization.CultureInfo.InvariantCulture),
                    pendingTotal.ToString("F2", System.Globalization.CultureInfo.InvariantCulture),
                    Escape(paidDate?.ToString("yyyy-MM-dd") ?? "—"),
                    Escape(c.PaymentTerms),
                    Escape(c.SLADetails)
                ));
            }

            // Summary row
            sb.AppendLine();
            sb.AppendLine($"\"TOTAL\",\"\",\"{contracts.Count} Contracts\",\"\",\"\",\"\",,,,\"{grandTotalEgp:F2}\",\"\",\"\",\"\",,,\"{grandTotalPaid:F2}\",\"\",\"\",\"\",\"\"");

            // CONTRACT PAYMENT TRANSACTIONS SECTION
            var paymentTransactions = BuildPaymentTransactions(contracts, rates, fromDate, toDate, txStatus);
            sb.AppendLine();
            sb.AppendLine();
            sb.AppendLine("CONTRACT PAYMENT TRANSACTIONS");
            sb.AppendLine("No.,Date,Contract Name,Contract Number,Vendor,Transaction Type,Description / Package,Payment Method,Reference,Amount,Currency,EGP Equivalent,Status,Invoice");
            int txIdx = 1;
            foreach (var tx in paymentTransactions)
            {
                sb.AppendLine(string.Join(",",
                    txIdx++,
                    tx.TransactionDate.ToString("yyyy-MM-dd"),
                    Escape(tx.ContractName),
                    Escape(tx.ContractNumber),
                    Escape(tx.VendorName ?? "N/A"),
                    Escape(tx.TransactionType),
                    Escape(tx.Title),
                    Escape(tx.PaymentType ?? "—"),
                    Escape(tx.Reference ?? "—"),
                    tx.Amount.ToString("F2", System.Globalization.CultureInfo.InvariantCulture),
                    Escape(tx.Currency),
                    tx.EgpAmount.ToString("F2", System.Globalization.CultureInfo.InvariantCulture),
                    Escape(tx.Status),
                    Escape(tx.InvoiceFileName ?? "—")
                ));
            }
            sb.AppendLine();
            sb.AppendLine($"\"TOTAL TRANSACTIONS\",\"{paymentTransactions.Count}\",\"\",\"\",\"\",\"\",\"\",\"\",,\"{paymentTransactions.Sum(t => t.EgpAmount):F2}\",\"\",\"\",\"\"");

            var preamble = System.Text.Encoding.UTF8.GetPreamble();
            var contentBytes = System.Text.Encoding.UTF8.GetBytes(sb.ToString());
            var fullBytes = new byte[preamble.Length + contentBytes.Length];
            Buffer.BlockCopy(preamble, 0, fullBytes, 0, preamble.Length);
            Buffer.BlockCopy(contentBytes, 0, fullBytes, preamble.Length, contentBytes.Length);

            var fileName = $"Contracts_Report_{ServiceCore.Helpers.CairoTime.Now:yyyyMMdd_HHmm}.csv";
            return File(fullBytes, "text/csv; charset=utf-8", fileName);
        }

        // --- ADVANCED PDF PRINT REPORT ---
        public async Task<IActionResult> ReportPrint(DateTime? fromDate, DateTime? toDate, string? status, int? contractTypeId, int? vendorId, string? txStatus = null)
        {
            var userIdString = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            var userId = int.TryParse(userIdString, out int id) ? id : 0;
            var currentUser = _db.Users.AsNoTracking().FirstOrDefault(u => u.Id == userId);
            int? userLocationId = HttpContext.ResolveEffectiveLocationId(currentUser?.LocationId);

            var query = _db.Contracts
                .Include(c => c.Vendor)
                .Include(c => c.ContractType)
                .Include(c => c.Payments)
                .Include(c => c.Renewals)
                .Include(c => c.ExtraLimits)
                .Include(c => c.Attachments)
                .AsQueryable();

            if (userLocationId.HasValue)
                query = query.Where(c => c.LocationId == null || c.LocationId == userLocationId.Value);

            if (fromDate.HasValue)
                query = query.Where(c => c.EndDate >= fromDate.Value.Date);
            if (toDate.HasValue)
                query = query.Where(c => c.StartDate <= toDate.Value.Date.AddDays(1).AddTicks(-1));

            if (!string.IsNullOrWhiteSpace(status))
            {
                if (status == "Expiring Soon")
                {
                    var now = ServiceCore.Helpers.CairoTime.Now;
                    query = query.Where(c => c.Status == "Active" && c.EndDate <= now.AddDays(30) && c.EndDate >= now);
                }
                else
                {
                    query = query.Where(c => c.Status == status);
                }
            }

            if (contractTypeId.HasValue && contractTypeId.Value > 0)
                query = query.Where(c => c.ContractTypeId == contractTypeId.Value);

            if (vendorId.HasValue && vendorId.Value > 0)
                query = query.Where(c => c.VendorId == vendorId.Value);

            var contracts = await query
                .OrderBy(c => c.StartDate)
                .ThenBy(c => c.Name)
                .ToListAsync();

            // Auto-align contracts having renewals to active renewal values:
            bool needSaveReports = false;
            foreach (var c in contracts)
            {
                var latestRn = c.Renewals?.OrderByDescending(r => r.RenewedAt).FirstOrDefault();
                if (latestRn != null)
                {
                    if (c.Value != latestRn.NewTotalCost)
                    {
                        c.Value = latestRn.NewTotalCost;
                        needSaveReports = true;
                    }
                    var currentExtra = c.ExtraLimits?.Where(el => el.ContractRenewalId == null).Sum(el => el.Price) ?? 0m;
                    if (c.ExtraSubscriptionPrice != currentExtra)
                    {
                        c.ExtraSubscriptionPrice = currentExtra;
                        needSaveReports = true;
                    }
                    if (latestRn.IsPaid && (!c.IsPaid || c.LastPaidAmount != (latestRn.PaidAmount > 0 ? latestRn.PaidAmount : latestRn.NewTotalCost)))
                    {
                        c.IsPaid = true;
                        c.LastPaidAmount = latestRn.PaidAmount > 0 ? latestRn.PaidAmount : latestRn.NewTotalCost;
                        c.LastPaidDate = latestRn.PaidDate ?? latestRn.RenewedAt;
                        c.PaymentType = latestRn.PaymentType;
                        needSaveReports = true;
                    }
                }
            }
            if (needSaveReports)
            {
                await _db.SaveChangesAsync();
            }

            var rates = await _currencyService.GetRatesRelativeToEgpAsync();

            decimal totalReportValueEgp = contracts.Sum(c =>
            {
                var latestRn = c.Renewals?.OrderByDescending(r => r.RenewedAt).FirstOrDefault();
                decimal baseCost = latestRn != null ? latestRn.NewTotalCost : c.Value;
                decimal extraCost = c.ExtraLimits?.Where(el => el.ContractRenewalId == null).Sum(el => el.Price) ?? c.ExtraSubscriptionPrice;
                decimal contractVal = baseCost + extraCost;
                return contractVal * (rates.TryGetValue(c.Currency ?? "EGP", out var r) ? r : 1m);
            });

            decimal totalPaymentsEgp = contracts
                .Where(c => c.Payments != null && c.Payments.Any())
                .Sum(c => c.Payments.Sum(p => p.Amount) * (rates.TryGetValue(c.Currency ?? "EGP", out var r) ? r : 1m));

            decimal paidPaymentsEgp = contracts.Sum(c =>
            {
                decimal paid = GetContractPaidAmount(c);
                return paid * (rates.TryGetValue(c.Currency ?? "EGP", out var r) ? r : 1m);
            });

            var printPaymentTransactions = BuildPaymentTransactions(contracts, rates, fromDate, toDate, txStatus);

            ViewBag.FromDate = fromDate?.ToString("yyyy-MM-dd");
            ViewBag.ToDate = toDate?.ToString("yyyy-MM-dd");
            ViewBag.Status = status;
            ViewBag.TxStatus = txStatus;
            ViewBag.TotalReportValueEgp = totalReportValueEgp;
            ViewBag.TotalPaymentsEgp = totalPaymentsEgp;
            ViewBag.PaidPaymentsEgp = paidPaymentsEgp;
            ViewBag.Rates = rates;
            ViewBag.PaymentTransactions = printPaymentTransactions;

            return View("ReportPrint", contracts);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UploadAttachment(int id, IFormFile file)
        {
            if (file == null || file.Length == 0) return RedirectToAction(nameof(Details), new { id });

            var contract = await _db.Contracts.FindAsync(id);
            if (contract == null) return NotFound();

            var (relativePath, physicalPath, fileSize) = await _fileStorage.SaveFileAsync(file, "contracts");

            var attachment = new ContractAttachment
            {
                ContractId = id,
                FileName = file.FileName,
                FilePath = relativePath,
                FileType = file.ContentType,
                FileSize = fileSize,
                UploadedById = GetCurrentUserId(),
                UploadedAt = ServiceCore.Helpers.CairoTime.Now
            };

            _db.ContractAttachments.Add(attachment);
            await _db.SaveChangesAsync();

            await LogHistory(id, "Attachment", $"Uploaded document: {file.FileName}");

            return RedirectToAction(nameof(Details), new { id });
        }

        [HttpGet]
        public async Task<IActionResult> ViewAttachment(int id)
        {
            var attachment = await _db.ContractAttachments.FindAsync(id);
            if (attachment == null) return NotFound();

            bool canView = await _permissionService.HasPermissionAsync(User, ServiceCore.Constants.Permissions.Contracts_ViewAttachment)
                || await _permissionService.HasPermissionAsync(User, ServiceCore.Constants.Permissions.Contracts_View)
                || User.IsInRole("Admin");

            if (!canView) return Forbid();

            var physicalPath = _fileStorage.ResolvePhysicalPath(attachment.FilePath);
            if (string.IsNullOrEmpty(physicalPath) || !System.IO.File.Exists(physicalPath))
            {
                return NotFound($"Attachment file not found: {attachment.FileName}");
            }

            var ext = Path.GetExtension(attachment.FileName).ToLowerInvariant();
            var contentType = ext switch
            {
                ".pdf" => "application/pdf",
                ".jpg" or ".jpeg" => "image/jpeg",
                ".png" => "image/png",
                ".gif" => "image/gif",
                ".txt" => "text/plain",
                ".doc" => "application/msword",
                ".docx" => "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
                ".xls" => "application/vnd.ms-excel",
                ".xlsx" => "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                _ => "application/octet-stream"
            };

            return PhysicalFile(physicalPath, contentType, attachment.FileName, enableRangeProcessing: true);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteAttachment(int id)
        {
            var attachment = await _db.ContractAttachments.FindAsync(id);
            if (attachment == null) return NotFound();

            bool canDelete = await _permissionService.HasPermissionAsync(User, ServiceCore.Constants.Permissions.Contracts_DeleteAttachment)
                || await _permissionService.HasPermissionAsync(User, ServiceCore.Constants.Permissions.Contracts_Manage)
                || User.IsInRole("Admin");

            if (!canDelete) return Forbid();

            var contractId = attachment.ContractId;
            var fileName = attachment.FileName;

            _fileStorage.DeleteFile(attachment.FilePath);

            _db.ContractAttachments.Remove(attachment);
            await _db.SaveChangesAsync();

            await LogHistory(contractId, "Attachment Deleted", $"Deleted document: {fileName}");
            TempData["Success"] = $"Attachment '{fileName}' deleted.";

            return RedirectToAction(nameof(Details), new { id = contractId });
        }

        // --- HELPERS ---
        private static decimal GetContractPaidAmount(Contract c)
        {
            var latestRn = c.Renewals?.OrderByDescending(r => r.RenewedAt).FirstOrDefault();
            if (latestRn != null)
            {
                if (latestRn.IsPaid)
                    return latestRn.PaidAmount > 0 ? latestRn.PaidAmount : latestRn.NewTotalCost;
                return 0m;
            }

            if (c.Payments != null && c.Payments.Any(p => p.Status == "Paid"))
                return c.Payments.Where(p => p.Status == "Paid").Sum(p => p.Amount);
            if (c.IsPaid && c.LastPaidAmount.HasValue && c.LastPaidAmount.Value > 0)
                return c.LastPaidAmount.Value;
            return 0m;
        }

        private static DateTime? GetContractPaidDate(Contract c)
        {
            var latestRn = c.Renewals?.OrderByDescending(r => r.RenewedAt).FirstOrDefault();
            if (latestRn != null)
            {
                if (latestRn.IsPaid)
                    return latestRn.PaidDate ?? latestRn.RenewedAt;
                return null;
            }

            if (c.Payments != null && c.Payments.Any(p => p.Status == "Paid"))
                return c.Payments.Where(p => p.Status == "Paid").Max(p => p.PaymentDate);
            if (c.IsPaid && c.LastPaidDate.HasValue)
                return c.LastPaidDate;
            return null;
        }

        private static List<ContractPaymentTransaction> BuildPaymentTransactions(
            IEnumerable<Contract> contracts,
            Dictionary<string, decimal> rates,
            DateTime? fromDate = null,
            DateTime? toDate = null,
            string? txStatus = null)
        {
            var txList = new List<ContractPaymentTransaction>();

            foreach (var c in contracts)
            {
                var curRate = rates.TryGetValue(c.Currency ?? "EGP", out var r) ? r : 1m;

                // 1. Renewals
                if (c.Renewals != null)
                {
                    foreach (var rn in c.Renewals)
                    {
                        var rDate = rn.PaidDate ?? rn.RenewedAt;
                        var rAmt = rn.IsPaid && rn.PaidAmount > 0 ? rn.PaidAmount : rn.NewTotalCost;
                        var rStatus = rn.IsPaid ? "Paid" : (rn.NewEndDate < ServiceCore.Helpers.CairoTime.Now ? "Overdue" : "Pending");
                        var rRate = rates.TryGetValue(rn.Currency ?? c.Currency ?? "EGP", out var rr) ? rr : curRate;

                        txList.Add(new ContractPaymentTransaction
                        {
                            ContractId = c.Id,
                            ContractName = c.Name,
                            ContractNumber = c.Number,
                            VendorName = c.Vendor?.Name,
                            TransactionType = "Renewal Subscription",
                            Title = rn.Title,
                            TransactionDate = rDate,
                            Amount = rAmt,
                            Currency = rn.Currency ?? c.Currency ?? "EGP",
                            EgpAmount = rAmt * rRate,
                            Status = rStatus,
                            PaymentType = rn.PaymentType,
                            Reference = rn.PaidReference,
                            AttachmentId = rn.AttachmentId,
                            InvoiceFileName = rn.InvoiceFileName
                        });
                    }
                }

                // 2. Extra Limits
                if (c.ExtraLimits != null)
                {
                    foreach (var el in c.ExtraLimits)
                    {
                        var elDate = el.PaidDate ?? el.DateAdded;
                        var elAmt = el.IsPaid && el.PaidAmount.HasValue && el.PaidAmount > 0 ? el.PaidAmount.Value : el.Price;
                        var elStatus = el.IsPaid ? "Paid" : "Pending";
                        var elRate = rates.TryGetValue(el.Currency ?? c.Currency ?? "EGP", out var er) ? er : curRate;
                        var elType = el.ContractRenewalId == null ? "Extra Subscription (Current)" : "Extra Subscription (Old)";

                        txList.Add(new ContractPaymentTransaction
                        {
                            ContractId = c.Id,
                            ContractName = c.Name,
                            ContractNumber = c.Number,
                            VendorName = c.Vendor?.Name,
                            TransactionType = elType,
                            Title = el.Title,
                            TransactionDate = elDate,
                            Amount = elAmt,
                            Currency = el.Currency ?? c.Currency ?? "EGP",
                            EgpAmount = elAmt * elRate,
                            Status = elStatus,
                            PaymentType = el.PaymentType,
                            Reference = el.PaidReference,
                            AttachmentId = el.AttachmentId,
                            InvoiceFileName = el.InvoiceFileName
                        });
                    }
                }

                // 3. Contract Payments (installments / scheduled payments)
                if (c.Payments != null)
                {
                    foreach (var p in c.Payments)
                    {
                        // Exclude payments already captured as extra limit ledger entries
                        if (!string.IsNullOrEmpty(p.Reference) && p.Reference.Contains("Extra Limit:"))
                            continue;

                        // If contract has renewals, subscription payments are handled by renewals
                        if (c.Renewals != null && c.Renewals.Any() && p.Reference != null && p.Reference.Contains("Subscription"))
                            continue;

                        var pDate = p.PaymentDate ?? p.DueDate;
                        txList.Add(new ContractPaymentTransaction
                        {
                            ContractId = c.Id,
                            ContractName = c.Name,
                            ContractNumber = c.Number,
                            VendorName = c.Vendor?.Name,
                            TransactionType = "Contract Installment",
                            Title = !string.IsNullOrWhiteSpace(p.Reference) ? p.Reference : $"{c.Name} Installment",
                            TransactionDate = pDate,
                            Amount = p.Amount,
                            Currency = c.Currency ?? "EGP",
                            EgpAmount = p.Amount * curRate,
                            Status = p.Status,
                            PaymentType = c.PaymentType,
                            Reference = p.Reference
                        });
                    }
                }

                // 4. Initial registration if no renewals and no payment rows
                if ((c.Renewals == null || !c.Renewals.Any()) && (c.Payments == null || !c.Payments.Any()))
                {
                    var cDate = c.LastPaidDate ?? c.StartDate;
                    var cAmt = c.IsPaid && c.LastPaidAmount.HasValue && c.LastPaidAmount > 0 ? c.LastPaidAmount.Value : c.Value;
                    var cStatus = c.IsPaid ? "Paid" : (c.EndDate < ServiceCore.Helpers.CairoTime.Now ? "Overdue" : "Pending");

                    txList.Add(new ContractPaymentTransaction
                    {
                        ContractId = c.Id,
                        ContractName = c.Name,
                        ContractNumber = c.Number,
                        VendorName = c.Vendor?.Name,
                        TransactionType = "Initial Subscription",
                        Title = $"{c.Name} (Initial Registration)",
                        TransactionDate = cDate,
                        Amount = cAmt,
                        Currency = c.Currency ?? "EGP",
                        EgpAmount = cAmt * curRate,
                        Status = cStatus,
                        PaymentType = c.PaymentType,
                        Reference = c.PaidReference
                    });
                }
            }

            // Apply date filters
            if (fromDate.HasValue)
                txList = txList.Where(t => t.TransactionDate.Date >= fromDate.Value.Date).ToList();

            if (toDate.HasValue)
                txList = txList.Where(t => t.TransactionDate.Date <= toDate.Value.Date).ToList();

            if (!string.IsNullOrWhiteSpace(txStatus))
                txList = txList.Where(t => string.Equals(t.Status, txStatus, StringComparison.OrdinalIgnoreCase)).ToList();

            return txList.OrderByDescending(t => t.TransactionDate).ToList();
        }

        private async Task LoadDropdowns()
        {
            ViewBag.Vendors = await _db.Vendors.OrderBy(v => v.Name).ToListAsync();
            ViewBag.ContractTypes = await _db.ContractTypes.OrderBy(t => t.Name).ToListAsync();
            ViewBag.Users = await _db.Users.Where(u => u.IsActive).OrderBy(u => u.Name).ToListAsync();
            ViewBag.Locations = await _db.Locations.OrderBy(l => l.Name).ToListAsync();
            ViewBag.LiveRates = await _currencyService.GetRatesRelativeToEgpAsync();
        }

        [HttpGet]
        public async Task<IActionResult> GetLiveRates()
        {
            var rates = await _currencyService.GetRatesRelativeToEgpAsync();
            return Json(rates);
        }

        private int? GetCurrentUserId()
        {
            var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (int.TryParse(userIdStr, out int userId)) return userId;
            return null;
        }

        private async Task LogHistory(int contractId, string action, string notes)
        {
            _db.ContractHistories.Add(new ContractHistory
            {
                ContractId = contractId,
                Action = action,
                Notes = notes,
                ChangedById = GetCurrentUserId(),
                Timestamp = ServiceCore.Helpers.CairoTime.Now
            });
            await _db.SaveChangesAsync();
        }

        // --- VENDORS ---
        [Authorize(Policy = ServiceCore.Constants.Permissions.Vendors_View)]
        public async Task<IActionResult> Vendors()
        {
            var vendors = await _db.Vendors.OrderBy(v => v.Name).ToListAsync();
            return View(vendors);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = ServiceCore.Constants.Permissions.Vendors_Manage)]
        public async Task<IActionResult> UpsertVendor(Vendor vendor)
        {
            if (!ModelState.IsValid) return RedirectToAction(nameof(Vendors));

            if (vendor.Id > 0)
            {
                var existing = await _db.Vendors.FindAsync(vendor.Id);
                if (existing != null)
                {
                    existing.Name = vendor.Name;
                    existing.ContactPerson = vendor.ContactPerson;
                    existing.Email = vendor.Email;
                    existing.Phone = vendor.Phone;
                    existing.Address = vendor.Address;
                    existing.Website = vendor.Website;
                    existing.Description = vendor.Description;
                    _db.Update(existing);
                }
            }
            else
            {
                vendor.CreatedAt = ServiceCore.Helpers.CairoTime.Now;
                _db.Add(vendor);
            }
            await _db.SaveChangesAsync();
            return RedirectToAction(nameof(Vendors));
        }

        // --- CONTRACT TYPES ---
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> ContractTypes()
        {
            var types = await _db.ContractTypes.OrderBy(t => t.Name).ToListAsync();
            return View(types);
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpsertContractType(ContractType type)
        {
            if (!ModelState.IsValid) return RedirectToAction(nameof(ContractTypes));

            if (type.Id > 0)
            {
                var existing = await _db.ContractTypes.FindAsync(type.Id);
                if (existing != null)
                {
                    existing.Name = type.Name;
                    existing.Description = type.Description;
                    _db.Update(existing);
                }
            }
            else
            {
                _db.Add(type);
            }
            await _db.SaveChangesAsync();
            return RedirectToAction(nameof(ContractTypes));
        }
    }
}

