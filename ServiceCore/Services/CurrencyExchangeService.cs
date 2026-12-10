using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;

namespace ServiceCore.Services
{
    public interface ICurrencyExchangeService
    {
        Task<Dictionary<string, decimal>> GetRatesRelativeToEgpAsync();
        decimal Convert(decimal amount, string fromCurrency, string toCurrency, Dictionary<string, decimal> rates);
    }

    /// <summary>
    /// Currency exchange rate service using the free Fawaz Ahmed Currency Exchange API
    /// (https://github.com/fawazahmed0/exchange-api) with in-memory caching and fallback to safe defaults.
    /// Primary endpoint: https://cdn.jsdelivr.net/npm/@fawazahmed0/currency-api@latest/v1/currencies/egp.min.json
    /// Fallback endpoint: https://latest.currency-api.pages.dev/v1/currencies/egp.min.json
    /// </summary>
    public class CurrencyExchangeService : ICurrencyExchangeService
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly ILogger<CurrencyExchangeService> _logger;

        // Cache rates for 6 hours
        private static Dictionary<string, decimal> _cachedRates = new(StringComparer.OrdinalIgnoreCase)
        {
            ["EGP"] = 1.0m,
            ["USD"] = 50.0m,
            ["EUR"] = 54.0m,
            ["GBP"] = 63.0m,
            ["SAR"] = 13.5m,
            ["AED"] = 13.6m
        };

        private static DateTime _lastUpdated = DateTime.MinValue;
        private static readonly SemaphoreSlim _semaphore = new(1, 1);
        private static readonly TimeSpan CacheDuration = TimeSpan.FromHours(6);

        private static readonly string[] Endpoints = new[]
        {
            "https://cdn.jsdelivr.net/npm/@fawazahmed0/currency-api@latest/v1/currencies/egp.min.json",
            "https://latest.currency-api.pages.dev/v1/currencies/egp.min.json"
        };

        public CurrencyExchangeService(IHttpClientFactory httpClientFactory, ILogger<CurrencyExchangeService> logger)
        {
            _httpClientFactory = httpClientFactory;
            _logger = logger;
        }

        public async Task<Dictionary<string, decimal>> GetRatesRelativeToEgpAsync()
        {
            if (DateTime.UtcNow - _lastUpdated < CacheDuration && _cachedRates.Count > 1)
            {
                return new Dictionary<string, decimal>(_cachedRates, StringComparer.OrdinalIgnoreCase);
            }

            await _semaphore.WaitAsync();
            try
            {
                if (DateTime.UtcNow - _lastUpdated < CacheDuration && _cachedRates.Count > 1)
                {
                    return new Dictionary<string, decimal>(_cachedRates, StringComparer.OrdinalIgnoreCase);
                }

                var fetched = await FetchRatesFromApiAsync();
                if (fetched != null && fetched.Count > 0)
                {
                    _cachedRates = fetched;
                    _lastUpdated = DateTime.UtcNow;
                    _logger.LogInformation("Successfully updated currency exchange rates from Fawaz Ahmed Exchange API. Rates: {Count}", fetched.Count);
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to update currency exchange rates from external API. Using fallback rates.");
            }
            finally
            {
                _semaphore.Release();
            }

            return new Dictionary<string, decimal>(_cachedRates, StringComparer.OrdinalIgnoreCase);
        }

        private async Task<Dictionary<string, decimal>?> FetchRatesFromApiAsync()
        {
            var client = _httpClientFactory.CreateClient();
            client.Timeout = TimeSpan.FromSeconds(8);

            foreach (var url in Endpoints)
            {
                try
                {
                    using var response = await client.GetAsync(url);
                    if (!response.IsSuccessStatusCode) continue;

                    var json = await response.Content.ReadAsStringAsync();
                    using var doc = JsonDocument.Parse(json);
                    
                    if (doc.RootElement.TryGetProperty("egp", out var egpObj))
                    {
                        var newRates = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase)
                        {
                            ["EGP"] = 1.0m
                        };

                        // The API returns 1 EGP = X ForeignCurrency (e.g. egp.usd = 0.01808)
                        // To get foreign currency rate in EGP (1 USD = Y EGP), we take 1 / rate
                        void TryAddCurrency(string code)
                        {
                            var lower = code.ToLowerInvariant();
                            if (egpObj.TryGetProperty(lower, out var prop) && prop.TryGetDecimal(out var rateInForeign) && rateInForeign > 0)
                            {
                                var rateInEgp = Math.Round(1.0m / rateInForeign, 2);
                                newRates[code.ToUpperInvariant()] = rateInEgp;
                            }
                        }

                        TryAddCurrency("USD");
                        TryAddCurrency("EUR");
                        TryAddCurrency("GBP");
                        TryAddCurrency("SAR");
                        TryAddCurrency("AED");
                        TryAddCurrency("KWD");
                        TryAddCurrency("QAR");

                        if (newRates.ContainsKey("USD"))
                        {
                            return newRates;
                        }
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogDebug(ex, "Failed fetching rates from {Url}", url);
                }
            }

            return null;
        }

        public decimal Convert(decimal amount, string fromCurrency, string toCurrency, Dictionary<string, decimal> rates)
        {
            if (string.Equals(fromCurrency, toCurrency, StringComparison.OrdinalIgnoreCase))
                return amount;

            var fromRate = rates.TryGetValue(fromCurrency ?? "EGP", out var fr) ? fr : 1.0m;
            var toRate = rates.TryGetValue(toCurrency ?? "EGP", out var tr) && tr > 0 ? tr : 1.0m;

            // (Amount in FromCurrency * FromCurrencyRateInEgp) / ToCurrencyRateInEgp
            return Math.Round((amount * fromRate) / toRate, 2);
        }
    }
}
