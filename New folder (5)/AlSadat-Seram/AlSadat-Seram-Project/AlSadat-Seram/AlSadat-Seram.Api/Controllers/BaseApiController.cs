using Application.DTOs.Files;
using Application.Services.contract.CurrentUserService;
using Application.Services.contract.LocalizationService;
using Domain.Common;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;

namespace AlSadat_Seram.Api.Controllers
{
    [ApiController]
    public abstract class BaseApiController : ControllerBase
    {
        protected readonly ILocalizationService Localization;
        private readonly ICurrentUserService _currentUser;

        protected BaseApiController(ILocalizationService localization, ICurrentUserService currentUser)
        {
            Localization = localization;
            _currentUser = currentUser;
        }

        /// <summary>
        /// The authenticated user's id, resolved exclusively from the token via
        /// ICurrentUserService. Null only on an [AllowAnonymous] action that was
        /// actually reached anonymously.
        /// </summary>
        protected string? CurrentUserId => _currentUser.UserId;

        /// <summary>
        /// Same as <see cref="CurrentUserId"/> but throws if the request is
        /// unauthenticated. Use only in actions that require [Authorize].
        /// </summary>
        protected string RequireCurrentUserId() => _currentUser.RequireUserId();

        /// <summary>
        /// Resolves MessageKey (if set) and the field errors' keys to localized text, stamps the trace id on a failure,
        /// then returns the result with its own StatusCode — success and failure both flow through here,
        /// no branching needed at the call site.
        /// </summary>
        protected IActionResult HandleResult<T>(Result<T> result)
        {
            if (!string.IsNullOrWhiteSpace(result.MessageKey))
                result.Message = Localization.Resolve(result.MessageKey, result.MessageArgs ?? []);

            if (!result.IsSuccess)
            {
                if (string.IsNullOrWhiteSpace(result.Message))
                    result.Message = Localization.Resolve(result.Code!);

                // A service's field errors carry keys (e.g. Common.InvalidValue); a literal passes through.
                if (result.Errors is { Count: > 0 } errors)
                    result.Errors = errors.ToDictionary(e => e.Key, e => e.Value.Select(m => Localization.Resolve(m)).ToArray());

                result.TraceId = Activity.Current?.Id ?? HttpContext.TraceIdentifier;
            }

            return StatusCode((int)result.StatusCode, result);
        }

        /// <summary>
        /// Sends a file (export, print, attachment) on success; a failure goes through
        /// <see cref="HandleResult{T}"/> like any other endpoint.
        /// </summary>
        protected IActionResult HandleFile(Result<FileDownload> result)
            => result is { IsSuccess: true, Data: { } file }
                ? File(file.Content, file.ContentType, file.FileName)
                : HandleResult(result);
    }
}