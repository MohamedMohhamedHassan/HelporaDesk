using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Mail;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace ServiceCore.Services
{
    public class SmtpEmailService : IEmailService
    {
        private readonly IConfiguration _configuration;
        private readonly ILogger<SmtpEmailService>? _logger;
        private const int MaxRetries = 3;
        private const int BaseDelayMs = 2000;

        public SmtpEmailService(IConfiguration configuration, ILogger<SmtpEmailService>? logger = null)
        {
            _configuration = configuration;
            _logger = logger;
        }

        public async Task SendEmailAsync(string to, string subject, string body)
        {
            try
            {
                var recipients = ParseValidRecipients(to).ToList();
                if (recipients.Count == 0)
                {
                    _logger?.LogWarning("SmtpEmailService: No valid recipients found.");
                    return;
                }

                var smtpHost = _configuration["Email:SmtpHost"];
                var smtpUsername = _configuration["Email:Username"];
                var smtpPassword = _configuration["Email:Password"];
                var fromEmail = _configuration["Email:FromEmail"];
                if (string.IsNullOrWhiteSpace(smtpHost)
                    || !int.TryParse(_configuration["Email:SmtpPort"], out var smtpPort)
                    || string.IsNullOrWhiteSpace(smtpUsername)
                    || string.IsNullOrWhiteSpace(smtpPassword)
                    || string.IsNullOrWhiteSpace(fromEmail))
                {
                    _logger?.LogWarning("SmtpEmailService is not configured; email delivery was skipped.");
                    return;
                }

                var fromName = _configuration["Email:FromName"] ?? "ServiceCore Support";

                for (int attempt = 1; attempt <= MaxRetries; attempt++)
                {
                    try
                    {
                        using var client = new SmtpClient(smtpHost, smtpPort)
                        {
                            EnableSsl = true,
                            UseDefaultCredentials = false,
                            Credentials = new NetworkCredential(smtpUsername, smtpPassword),
                            Timeout = 30000
                        };

                        var mailMessage = new MailMessage
                        {
                            From = new MailAddress(fromEmail, fromName),
                            Subject = subject,
                            Body = body,
                            IsBodyHtml = true
                        };

                        foreach (var recipient in recipients)
                        {
                            mailMessage.To.Add(recipient);
                        }

                        await client.SendMailAsync(mailMessage);
                        _logger?.LogInformation("SmtpEmailService: Email delivery completed for {RecipientCount} recipient(s).", recipients.Count);
                        return; // Success — exit retry loop
                    }
                    catch (SmtpException smtpEx) when (attempt < MaxRetries && IsTransientError(smtpEx))
                    {
                        var delay = BaseDelayMs * (int)Math.Pow(2, attempt - 1);
                        _logger?.LogWarning("SmtpEmailService: Transient SMTP error on attempt {Attempt}/{MaxRetries}. Retrying in {Delay}ms...",
                            attempt, MaxRetries, delay);
                        await Task.Delay(delay);
                    }
                }

                // Final attempt (no catch — let it propagate to outer handler)
                _logger?.LogWarning("SmtpEmailService: All {MaxRetries} retry attempts exhausted.", MaxRetries);
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "SmtpEmailService error while sending email.");
            }
        }

        private static bool IsTransientError(SmtpException ex)
        {
            // Gmail 4.2.1 "please try again later" and other transient SMTP errors
            var message = ex.Message ?? string.Empty;
            return ex.StatusCode == SmtpStatusCode.ServiceNotAvailable
                || ex.StatusCode == SmtpStatusCode.MailboxBusy
                || ex.StatusCode == SmtpStatusCode.ServiceClosingTransmissionChannel
                || message.Contains("4.2.1", StringComparison.OrdinalIgnoreCase)
                || message.Contains("try again later", StringComparison.OrdinalIgnoreCase)
                || message.Contains("too many connections", StringComparison.OrdinalIgnoreCase);
        }

        private static IEnumerable<MailAddress> ParseValidRecipients(string? addresses)
        {
            if (string.IsNullOrWhiteSpace(addresses))
            {
                yield break;
            }

            foreach (var part in Regex.Split(addresses, "[;,]"))
            {
                var value = part.Trim();
                if (string.IsNullOrWhiteSpace(value))
                {
                    continue;
                }

                MailAddress? address = null;
                try
                {
                    address = new MailAddress(value);
                }
                catch (FormatException)
                {
                    continue;
                }

                yield return address;
            }
        }
    }
}
