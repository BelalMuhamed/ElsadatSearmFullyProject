using Application.Services.contract.LocalizationService;
using Domain.Entities.Users;
using Microsoft.AspNetCore.Http;
using System;
using System.Security.Claims;

namespace Infrastructure.Services.LocalizationServices
{
    public class LocalizationService : ILocalizationService
    {
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly Lazy<string> _resolvedLanguage;

        public LocalizationService(IHttpContextAccessor httpContextAccessor)
        {
            _httpContextAccessor = httpContextAccessor;
            _resolvedLanguage = new Lazy<string>(ResolveLanguage);
        }

        public string CurrentLanguage => _resolvedLanguage.Value;

        public string Resolve(string keyOrLiteral, params object[] args)
        {
            if (string.IsNullOrWhiteSpace(keyOrLiteral))
                return keyOrLiteral;

            if (!LocalizationResources.Messages.TryGetValue(keyOrLiteral, out var pair))
                return keyOrLiteral; // not a known key -> treat as legacy literal message

            var template = CurrentLanguage == "en" ? pair.En : pair.Ar;
            return args is { Length: > 0 } ? string.Format(template, args) : template;
        }

        public IReadOnlyList<string> AllTexts(string keyOrLiteral)
            => LocalizationResources.Messages.TryGetValue(keyOrLiteral, out var pair) ? [pair.Ar, pair.En] : [keyOrLiteral];

        private string ResolveLanguage()
        {
            var header = _httpContextAccessor.HttpContext?.Request.Headers["Accept-Language"].ToString();
            if (!string.IsNullOrWhiteSpace(header) && header.StartsWith("en", StringComparison.OrdinalIgnoreCase))
                return "en";

            // The frontend sends the language of the build it runs (D48), which follows the user's
            // saved preference after sign-in (UserPreferences.Language); anything else gets Arabic.
            return "ar";
        }
    }
}