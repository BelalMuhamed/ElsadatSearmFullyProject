using Application.Common;
using Application.DTOs.Authorization;
using Application.DTOs.Settings;
using Application.Services.contract.LocalizationService;
using Application.Services.contract.Settings;
using Domain.Common;
using Domain.Entities;
using Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using System.Net;

namespace Infrastructure.Services.Settings;

/// <inheritdoc cref="IDepartmentService" />
public sealed class DepartmentService(AppDbContext context, ILocalizationService localization) : IDepartmentService
{
    private const string NotFound = "Department.NotFound";
    private const string NameTaken = "Department.NameTaken";
    private const string InUse = "Department.InUse";
    private const string Saved = "Department.Saved";

    /// <inheritdoc />
    public async Task<Result<IReadOnlyList<DepartmentDto>>> ListAsync(CancellationToken cancellationToken = default)
    {
        var language = localization.CurrentLanguage;
        var rows = await context.Department
            .AsNoTracking()
            .OrderByName(language)
            .Select(d => new
            {
                d.Id,
                d.NameAr,
                d.NameEn,
                d.IsActive,
                Employees = context.Employee.Count(e => e.DepartmentID == d.Id && !e.IsDeleted),
                InUse = context.Employee.Any(e => e.DepartmentID == d.Id)
            })
            .ToListAsync(cancellationToken);

        IReadOnlyList<DepartmentDto> list = rows
            .Select(d => new DepartmentDto(d.Id, LocalizedNames.Pick(d.NameAr, d.NameEn, language), d.NameAr, d.NameEn,
                d.IsActive, d.Employees, !d.InUse))
            .ToList();
        return Result<IReadOnlyList<DepartmentDto>>.Success(list, HttpStatusCode.OK);
    }

    /// <inheritdoc />
    public async Task<Result<CreatedIdDto>> AddAsync(ReferenceNameRequest request, CancellationToken cancellationToken = default)
    {
        if (await NameExistsAsync(request, exceptId: null, cancellationToken))
            return Result<CreatedIdDto>.FailureKey(NameTaken, HttpStatusCode.Conflict);

        var department = new Department();
        LocalizedNames.Apply(department, request.NameAr, request.NameEn);
        context.Department.Add(department);
        await context.SaveChangesAsync(cancellationToken);
        return Result<CreatedIdDto>.SuccessKey(Saved, new CreatedIdDto(department.Id), HttpStatusCode.Created);
    }

    /// <inheritdoc />
    public async Task<Result<CreatedIdDto>> UpdateAsync(int id, ReferenceNameRequest request, CancellationToken cancellationToken = default)
    {
        var department = await context.Department.FirstOrDefaultAsync(d => d.Id == id, cancellationToken);
        if (department is null)
            return Result<CreatedIdDto>.FailureKey(NotFound, HttpStatusCode.NotFound);
        if (await NameExistsAsync(request, exceptId: id, cancellationToken))
            return Result<CreatedIdDto>.FailureKey(NameTaken, HttpStatusCode.Conflict);

        LocalizedNames.Apply(department, request.NameAr, request.NameEn);
        await context.SaveChangesAsync(cancellationToken);
        return Result<CreatedIdDto>.SuccessKey(Saved, new CreatedIdDto(id));
    }

    /// <inheritdoc />
    public async Task<Result<CreatedIdDto>> SetActiveAsync(int id, bool isActive, CancellationToken cancellationToken = default)
    {
        var department = await context.Department.FirstOrDefaultAsync(d => d.Id == id, cancellationToken);
        if (department is null)
            return Result<CreatedIdDto>.FailureKey(NotFound, HttpStatusCode.NotFound);

        department.IsActive = isActive;
        await context.SaveChangesAsync(cancellationToken);
        return Result<CreatedIdDto>.SuccessKey(isActive ? "Department.Activated" : "Department.Deactivated", new CreatedIdDto(id));
    }

    /// <inheritdoc />
    public async Task<Result<CreatedIdDto>> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var department = await context.Department.FirstOrDefaultAsync(d => d.Id == id, cancellationToken);
        if (department is null)
            return Result<CreatedIdDto>.FailureKey(NotFound, HttpStatusCode.NotFound);
        if (await context.Employee.AnyAsync(e => e.DepartmentID == id, cancellationToken))
            return Result<CreatedIdDto>.FailureKey(InUse, HttpStatusCode.Conflict);

        context.Department.Remove(department);
        try
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (SqlErrors.IsForeignKeyViolation(exception))
        {
            // An employee came in meanwhile.
            return Result<CreatedIdDto>.FailureKey(InUse, HttpStatusCode.Conflict);
        }
        return Result<CreatedIdDto>.SuccessKey("Department.Deleted", new CreatedIdDto(id));
    }

    private Task<bool> NameExistsAsync(ReferenceNameRequest request, int? exceptId, CancellationToken cancellationToken)
    {
        var name = request.NameAr.Trim();
        return context.Department.AnyAsync(d => d.NameAr == name && d.Id != exceptId, cancellationToken);
    }
}
