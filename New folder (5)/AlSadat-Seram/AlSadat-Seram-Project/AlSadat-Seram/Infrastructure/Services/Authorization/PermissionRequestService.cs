using Application.DTOs.Approvals;
using Application.DTOs.Authorization;
using Application.Services.contract.Approvals;
using Application.Services.contract.Authorization;
using Domain.Common;
using Domain.Enums;
using Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using System.Net;

namespace Infrastructure.Services.Authorization;

/// <inheritdoc cref="IPermissionRequestService" />
public sealed class PermissionRequestService(AppDbContext context, IApprovalService approvals) : IPermissionRequestService
{
    /// <inheritdoc />
    public async Task<Result<PermissionRequestCreatedDto>> SubmitAsync(CreatePermissionRequest request, CancellationToken cancellationToken = default)
    {
        var code = request.permissionCode.Trim();
        var permissionId = await context.Permissions
            .Where(p => p.Code == code)
            .Select(p => (int?)p.Id)
            .FirstOrDefaultAsync(cancellationToken);
        if (permissionId is null)
            return Result<PermissionRequestCreatedDto>.FailureKey("Permission.Unknown", HttpStatusCode.BadRequest);

        var submitted = await approvals.SubmitAsync(
            new ApprovalSubmission(ApprovalType.PermissionRequest, null, request.reason, PermissionRequestPayload.Write(permissionId.Value)),
            cancellationToken);
        if (!submitted.IsSuccess)
            return new Result<PermissionRequestCreatedDto>
            {
                IsSuccess = false,
                MessageKey = submitted.MessageKey,
                Message = submitted.Message,
                StatusCode = submitted.StatusCode,
                Errors = submitted.Errors
            };

        return Result<PermissionRequestCreatedDto>.SuccessKey(
            "Permission.RequestSent", new PermissionRequestCreatedDto(submitted.Data!.Id), HttpStatusCode.Created);
    }
}

/// <summary>
/// The <c>Payload</c> of a <c>PermissionRequest</c>: <c>{"permissionId":42}</c>, always written the
/// same way so a pending duplicate is found by comparing the text (contract M1 §1.6).
/// </summary>
internal static class PermissionRequestPayload
{
    public static string Write(int permissionId) => $"{{\"permissionId\":{permissionId}}}";

    /// <summary>The permission id, or null for a payload this type never writes.</summary>
    public static int? Read(string? payload)
    {
        if (payload is null)
            return null;
        using var json = System.Text.Json.JsonDocument.Parse(payload);
        return json.RootElement.TryGetProperty("permissionId", out var id) && id.TryGetInt32(out var value) ? value : null;
    }
}
