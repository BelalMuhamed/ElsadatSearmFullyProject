using Domain.Entities.Authorization;
using Domain.Entities.Users;
using Infrastructure.Services.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Caching.Hybrid;
using System.Data.Common;

namespace Infrastructure.Data.Interceptors;

/// <summary>
/// Forgets a user's cached access (D3, <c>perm:{userId}</c>) once a change to it is really committed:
/// their security stamp, deletion, status, category, «must change password» or super-admin flag, or
/// one of their permission overrides. Right after the save when there is no transaction, at the
/// commit when there is one, never after a rollback — so old services that change a user are covered
/// too. A change to a category's permissions is invalidated by the category service, which knows the
/// users on it. Scoped, like its <see cref="AppDbContext"/>; depends on the cache only (no context cycle).
/// </summary>
public sealed class UserAccessInvalidationInterceptor(HybridCache cache) : SaveChangesInterceptor, IDbTransactionInterceptor
{
    private static readonly string[] AccessProperties =
    [
        nameof(ApplicationUser.SecurityStamp),
        nameof(ApplicationUser.IsDeleted),
        nameof(ApplicationUser.Status),
        nameof(ApplicationUser.PermissionCategoryId),
        nameof(ApplicationUser.MustChangePassword),
        nameof(ApplicationUser.IsSuperAdmin)
    ];

    private readonly HashSet<string> _saving = [];
    private readonly HashSet<string> _pending = [];

    /// <inheritdoc />
    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        Collect(eventData.Context);
        return result;
    }

    /// <inheritdoc />
    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        Collect(eventData.Context);
        return ValueTask.FromResult(result);
    }

    /// <inheritdoc />
    public override int SavedChanges(SaveChangesCompletedEventData eventData, int result)
    {
        if (Saved(eventData.Context))
            FlushAsync(CancellationToken.None).AsTask().GetAwaiter().GetResult();
        return result;
    }

    /// <inheritdoc />
    public override async ValueTask<int> SavedChangesAsync(
        SaveChangesCompletedEventData eventData, int result, CancellationToken cancellationToken = default)
    {
        if (Saved(eventData.Context))
            await FlushAsync(cancellationToken);
        return result;
    }

    /// <inheritdoc />
    public override void SaveChangesFailed(DbContextErrorEventData eventData) => _saving.Clear();

    /// <inheritdoc />
    public override Task SaveChangesFailedAsync(DbContextErrorEventData eventData, CancellationToken cancellationToken = default)
    {
        _saving.Clear();
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public void TransactionCommitted(DbTransaction transaction, TransactionEndEventData eventData)
        => FlushAsync(CancellationToken.None).AsTask().GetAwaiter().GetResult();

    /// <inheritdoc />
    public Task TransactionCommittedAsync(DbTransaction transaction, TransactionEndEventData eventData, CancellationToken cancellationToken = default)
        => FlushAsync(cancellationToken).AsTask();

    /// <inheritdoc />
    public void TransactionRolledBack(DbTransaction transaction, TransactionEndEventData eventData) => _pending.Clear();

    /// <inheritdoc />
    public Task TransactionRolledBackAsync(DbTransaction transaction, TransactionEndEventData eventData, CancellationToken cancellationToken = default)
    {
        _pending.Clear();
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public void TransactionFailed(DbTransaction transaction, TransactionErrorEventData eventData) => _pending.Clear();

    /// <inheritdoc />
    public Task TransactionFailedAsync(DbTransaction transaction, TransactionErrorEventData eventData, CancellationToken cancellationToken = default)
    {
        _pending.Clear();
        return Task.CompletedTask;
    }

    private void Collect(DbContext? context)
    {
        _saving.Clear();
        if (context is null)
            return;

        foreach (var entry in context.ChangeTracker.Entries<ApplicationUser>())
        {
            if (entry.State == EntityState.Deleted || (entry.State == EntityState.Modified && ChangesAccess(entry)))
                _saving.Add(entry.Entity.Id);
        }

        foreach (var entry in context.ChangeTracker.Entries<UserPermissionOverride>())
        {
            if (entry.State is EntityState.Added or EntityState.Modified or EntityState.Deleted)
                _saving.Add(entry.Entity.UserId);
        }
    }

    private static bool ChangesAccess(EntityEntry<ApplicationUser> entry) =>
        AccessProperties.Any(name => entry.Property(name).IsModified);

    /// <summary>Moves what was saved to the pending list; true when it can be flushed now (no transaction).</summary>
    private bool Saved(DbContext? context)
    {
        _pending.UnionWith(_saving);
        _saving.Clear();
        return context?.Database.CurrentTransaction is null;
    }

    private async ValueTask FlushAsync(CancellationToken cancellationToken)
    {
        if (_pending.Count == 0)
            return;

        var keys = _pending.Select(UserAccessService.KeyOf).ToList();
        _pending.Clear();
        await cache.RemoveAsync(keys, cancellationToken);
    }
}
