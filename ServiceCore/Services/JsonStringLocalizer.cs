using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Localization;

namespace ServiceCore.Services
{
    public class JsonStringLocalizer
    {
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly Dictionary<string, string> _enDictionary;
        private readonly Dictionary<string, string> _arDictionary;

        public JsonStringLocalizer(IHttpContextAccessor httpContextAccessor, IWebHostEnvironment env)
        {
            _httpContextAccessor = httpContextAccessor;
            
            var enPath = Path.Combine(env.ContentRootPath, "Resources", "en.json");
            var arPath = Path.Combine(env.ContentRootPath, "Resources", "ar.json");

            _enDictionary = File.Exists(enPath) 
                ? JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(enPath)) ?? new Dictionary<string, string>() 
                : new Dictionary<string, string>();
            
            _arDictionary = File.Exists(arPath) 
                ? JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(arPath)) ?? new Dictionary<string, string>() 
                : new Dictionary<string, string>();
        }

        public string this[string key]
        {
            get
            {
                var feature = _httpContextAccessor.HttpContext?.Features.Get<IRequestCultureFeature>();
                var culture = feature?.RequestCulture.Culture.TwoLetterISOLanguageName ?? "en";
                
                if (culture == "ar" && _arDictionary.TryGetValue(key, out var arVal))
                {
                    return arVal;
                }
                
                if (_enDictionary.TryGetValue(key, out var enVal))
                {
                    return enVal;
                }
                
                return key; // Fallback
            }
        }
        
        public bool IsArabic => (_httpContextAccessor.HttpContext?.Features.Get<IRequestCultureFeature>()?.RequestCulture.Culture.TwoLetterISOLanguageName ?? "en") == "ar";
    }
}
