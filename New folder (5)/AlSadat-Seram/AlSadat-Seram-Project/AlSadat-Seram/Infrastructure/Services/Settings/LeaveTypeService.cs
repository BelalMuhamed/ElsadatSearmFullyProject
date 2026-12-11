using Application.Common;
using Application.DTOs.Authorization;
using Application.DTOs.Settings;
using Application.Services.contract.LocalizationService;
using Application.Services.contract.Settings;
using Domain.Common;
using Domain.Entities.HR;
using Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using System.Net;

namespace Infrastructure.Services.Settings;

/// <inheritdoc cref="ILeaveTypeService" />
public sealed class LeaveTypeService(AppDbContext context, ILocalizationService localization) : ILeaveTypeService
{
    private const string NotFound = "LeaveType.NotFound";
    private const string NameTaken = "LeaveType.NameTaken";
    private const string InUse = "LeaveType.InUse";
    private const string Saved = "LeaveType.Saved";

    /// <inheritdoc />
    public async Task<Result<IReadOnlyList<LeaveTypeDto>>> ListAsync(CancellationToken cancellationToken = default)
    {
        var language = localization.CurrentLanguage;
        var rows = await context.LeaveType
            .AsNoTracking()
            .OrderByName(language)
            .Select(l => new
            {
                l.Id,
                l.NameAr,
                l.NameEn,
                l.AnnualDays,
                l.IsPaid,
                l.IsActive,
                InUse = context.EmployeeLeaveBalance.Any(b => b.LeaveTypeId == l.Id)
                        || context.EmployeeLeaveRequest.Any(r => r.LeaveTypeId == l.Id)
            })
            .ToListAsync(cancellationToken);

        IReadOnlyList<LeaveTypeDto> list = rows
            .Select(l => new LeaveTypeDto(l.Id, LocalizedNames.Pick(l.NameAr, l.NameEn, language), l.NameAr, l.NameEn,
                l.AnnualDays, l.IsPaid, l.IsActive, !l.InUse))
            .ToList();
        return Result<IReadOnlyList<LeaveTypeDto>>.Success(list, HttpStatusCode.OK);
    }

    /// <inheritdoc />
    public async Task<Result<CreatedIdDto>> AddAsync(LeaveTypeRequest request, CancellationToken cancellationToken = default)
    {
        if (await NameExistsAsync(request, exceptId: null, cancellationToken))
            return Result<CreatedIdDto>.FailureKey(NameTaken, HttpStatusCode.Conflict);

        var leaveType = new LeaveType();
        Apply(leaveType, request);
        context.LeaveType.Add(leaveType);
        await context.SaveChangesAsync(cancellationToken);
        return Result<CreatedIdDto>.SuccessKey(Saved, new CreatedIdDto(leaveType.Id), HttpStatusCode.Created);
    }

    /// <inheritdoc />
    public async Task<Result<CreatedIdDto>> UpdateAsync(int id, LeaveTypeRequest request, CancellationToken cancellationToken = default)
    {
        var leaveType = await context.LeaveType.FirstOrDefaultAsync(l => l.Id == id, cancellationToken);
        if (leaveType is null)
            return Result<CreatedIdDto>.FailureKey(NotFound, HttpStatusCode.NotFound);
        if (await NameExistsAsync(request, exceptId: id, cancellationToken))
            return Result<CreatedIdDto>.FailureKey(NameTaken, HttpStatusCode.Conflict);

        Apply(leaveType, request);
        await context.SaveChangesAsync(cancellationToken);
        return Result<CreatedIdDto>.SuccessKey(Saved, new CreatedIdDto(id));
    }

    /// <inheritdoc />
    public async Task<Result<CreatedIdDto>> SetActiveAsync(int id, bool isActive, CancellationToken cancellationToken = default)
    {
        var leaveType = await context.LeaveType.FirstOrDefaultAsync(l => l.Id == id, cancellationToken);
        if (leaveType is null)
            return Result<CreatedIdDto>.FailureKey(NotFound, HttpStatusCode.NotFound);

        leaveType.IsActive = isActive;
        await context.SaveChangesAsync(cancellationToken);
        return Result<CreatedIdDto>.SuccessKey(isActive ? "LeaveType.Activated" : "LeaveType.Deactivated", new CreatedIdDto(id));
    }

    /// <inheritdoc />
    public async Task<Result<CreatedIdDto>> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var leaveType = await context.LeaveType.FirstOrDefaultAsync(l => l.Id == id, cancellationToken);
        if (leaveType is null)
            return Result<CreatedIdDto>.FailureKey(NotFound, HttpStatusCode.NotFound);
        if (await context.EmployeeLeaveBalance.AnyAsync(b => b.LeaveTypeId == id, cancellationToken)
            || await context.EmployeeLeaveRequest.AnyAsync(r => r.LeaveTypeId == id, cancellationToken))
            return Result<CreatedIdDto>.FailureKey(InUse, HttpStatusCode.Conflict);

        context.LeaveType.Remove(leaveType);
        try
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (SqlErrors.IsForeignKeyViolation(exception))
        {
            // A balance or a request came in meanwhile.
            return Result<CreatedIdDto>.FailureKey(InUse, HttpStatusCode.Conflict);
        }
        return Result<CreatedIdDto>.SuccessKey("LeaveType.Deleted", new CreatedIdDto(id));
    }

    private static void Apply(LeaveType leaveType, LeaveTypeRequest request)
    {
        LocalizedNames.Apply(leaveType, request.NameAr, request.NameEn);
        leaveType.AnnualDays = request.AnnualDays;
        leaveType.IsPaid = request.IsPaid;
    }

    private Task<bool> NameExistsAsync(LeaveTypeRequest request, int? exceptId, CancellationToken cancellationToken)
    {
        var name = request.NameAr.Trim();
        return context.LeaveType.AnyAsync(l => l.NameAr == name && l.Id != exceptId, cancellationToken);
    }
}
