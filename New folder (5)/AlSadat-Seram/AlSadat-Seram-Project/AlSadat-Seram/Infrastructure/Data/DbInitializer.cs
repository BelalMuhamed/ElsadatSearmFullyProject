using Domain.Common;
using Domain.Entities;
using Domain.Entities.HR;
using Domain.Entities.Authorization;
using Domain.Entities.copounModel;
using Domain.Entities.Finance;
using Domain.Entities.Users;
using Domain.Enums;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Infrastructure.Data
{
    public class DbInitializer
    {
        private static readonly PasswordHasher<ApplicationUser> PasswordHasher = new();

        /// <summary>
        /// Orchestrates database seeding. Each step is independent and gated on its own
        /// "table empty" check, so re-running this after a partial seed only fills the gaps.
        /// This is NOT yet idempotent upsert-by-code (that lands with the permission
        /// catalogue in Phase 3) — it's still "seed once if empty", just decomposed and
        /// no longer sourcing secrets from a hardcoded literal.
        /// </summary>
        public static async Task SeedAsync(AppDbContext context, IConfiguration configuration)
        {
            await SeedLocationsAsync(context);

            await SeedPermissionCatalogAsync(context, new PermissionCatalog());
            await SeedLeaveTypesAsync(context);
            await SeedUsersAsync(context, configuration);

            await SeedAccountsAsync(context);
            await SeedBillDiscountsAsync(context);
            await SeedCouponsAsync(context);
        }
        private static async Task SeedLocationsAsync(AppDbContext context)
        {
            if (context.Governrate.Any())
                return;

            var governrates = RegionSeed.Governorates.Select(g => new Governrate
            {
                NameAr = g.NameAr,
                NameEn = g.NameEn,
                Cities = g.Cities.Select(c => new City { NameAr = c.NameAr, NameEn = c.NameEn }).ToList()
            }).ToList();

            context.Governrate.AddRange(governrates);
            await context.SaveChangesAsync();
        }

        /// <summary>The leave types of screen 77, for a database without any (contract M2 §1.4).</summary>
        private static async Task SeedLeaveTypesAsync(AppDbContext context)
        {
            if (await context.LeaveType.AnyAsync())
                return;

            context.LeaveType.AddRange(
                new LeaveType { NameAr = "اعتيادية", NameEn = "Annual", AnnualDays = 21, IsPaid = true },
                new LeaveType { NameAr = "عارضة", NameEn = "Casual", AnnualDays = 6, IsPaid = true },
                new LeaveType { NameAr = "مرضية", NameEn = "Sick", AnnualDays = 15, IsPaid = true },
                new LeaveType { NameAr = "بدون مرتب", NameEn = "Unpaid" });
            await context.SaveChangesAsync();
        }

        /// <summary>
        /// Every seeded account shares one password sourced from Auth:SeedUsersPassword (no
        /// hardcoded credential here). The two admins are super admins; the demo users go on the
        /// categories the M1PermissionMatrix migration created (D63), so this runs after the catalog.
        /// </summary>
        private static async Task SeedUsersAsync(AppDbContext context, IConfiguration configuration)
        {
            if (context.Users.Any())
                return;

            var seedPassword = configuration["Auth:SeedUsersPassword"]
                ?? throw new InvalidOperationException(
                    "Auth:SeedUsersPassword is not configured. Set it via 'dotnet user-secrets set \"Auth:SeedUsersPassword\" \"<password>\"' before seeding.");

            var hashedPassword = PasswordHasher.HashPassword(null!, seedPassword);

            context.Users.AddRange(
                new ApplicationUser
                {
                    IsSuperAdmin = true,
                    FullName = "Mahmoud Elweswemy",
                    UserName = "m.elweswemy",
                    Email = "Weso430@gmail.com",
                    NormalizedUserName = "m.elweswemy".ToUpper(),
                    NormalizedEmail = "Weso430@gmail.com".ToUpper(),
                    SecurityStamp = Guid.NewGuid().ToString(),
                    ConcurrencyStamp = Guid.NewGuid().ToString(),
                    PasswordHash = hashedPassword,
                    PhoneNumber = "01032500077",
                    Gender = Gender.Male,
                    CityID = 1,
                },
                new ApplicationUser
                {
                    IsSuperAdmin = true,
                    FullName = "Belal Basal",
                    UserName = "b.basal",
                    Email = "basalbelal25@gmail.com",
                    NormalizedUserName = "b.basal".ToUpper(),
                    NormalizedEmail = "basalbelal25@gmail.com".ToUpper(),
                    SecurityStamp = Guid.NewGuid().ToString(),
                    ConcurrencyStamp = Guid.NewGuid().ToString(),
                    PasswordHash = hashedPassword,
                    PhoneNumber = "01008319684",
                    Gender = Gender.Male,
                    CityID = 1,
                },
                new ApplicationUser
                {
                    PermissionCategoryId = (int)SeedPermissionCategory.HrEmployee,
                    FullName = "Hr",
                    UserName = "Hr",
                    Email = "Hr@gmail.com",
                    NormalizedUserName = "Hr".ToUpper(),
                    NormalizedEmail = "Hr@gmail.com".ToUpper(),
                    SecurityStamp = Guid.NewGuid().ToString(),
                    ConcurrencyStamp = Guid.NewGuid().ToString(),
                    PasswordHash = hashedPassword,
                    PhoneNumber = "01008219684",
                    Gender = Gender.Male,
                    CityID = 1,
                },
                new ApplicationUser
                {
                    PermissionCategoryId = (int)SeedPermissionCategory.Accountant,
                    FullName = "Accountatnt",
                    UserName = "accountatnt",
                    Email = "Accountatnt@gmail.com",
                    NormalizedUserName = "accountatnt".ToUpper(),
                    NormalizedEmail = "Accountatnt@gmail.com".ToUpper(),
                    SecurityStamp = Guid.NewGuid().ToString(),
                    ConcurrencyStamp = Guid.NewGuid().ToString(),
                    PasswordHash = hashedPassword,
                    PhoneNumber = "01008218684",
                    Gender = Gender.Male,
                    CityID = 1,
                },
                new ApplicationUser
                {
                    PermissionCategoryId = (int)SeedPermissionCategory.Storekeeper,
                    FullName = "Stock Manager",
                    UserName = "stockManager",
                    Email = "stockManager@gmail.com",
                    NormalizedUserName = "stockManager".ToUpper(),
                    NormalizedEmail = "stockManager@gmail.com".ToUpper(),
                    SecurityStamp = Guid.NewGuid().ToString(),
                    ConcurrencyStamp = Guid.NewGuid().ToString(),
                    PasswordHash = hashedPassword,
                    PhoneNumber = "01008218784",
                    Gender = Gender.Male,
                    CityID = 1,
                }
            );

            // Inserted directly, so Identity's «lockout for new users» isn't applied: 5 wrong
            // passwords must lock these accounts too (423 Auth.AccountLocked).
            foreach (var user in context.Users.Local)
                user.LockoutEnabled = true;

            await context.SaveChangesAsync();
        }

        /// <summary>
        /// Idempotent upsert-by-code of the permission matrix (contract M1 §1.2): modules, then
        /// screens, then permissions, each saved before the next links to it. Names, order and flags
        /// follow the code; nothing is ever deleted (D71) — a code in the database that the catalog no
        /// longer declares is only reported. A permission created here for the first time is added to
        /// its <c>SeedCategories</c>; an existing one never is again, so an admin's removal sticks.
        /// </summary>
        private static async Task SeedPermissionCatalogAsync(AppDbContext context, IPermissionCatalog catalog)
        {
            var modules = await context.Set<Domain.Entities.Authorization.Module>().ToDictionaryAsync(m => m.Code);
            foreach (var definition in catalog.Modules)
            {
                if (!modules.TryGetValue(definition.ModuleCode, out var module))
                {
                    module = new Domain.Entities.Authorization.Module { Code = definition.ModuleCode };
                    context.Add(module);
                    modules[module.Code] = module;
                }

                module.NameAr = definition.NameAr;
                module.NameEn = definition.NameEn;
                module.SortOrder = definition.SortOrder;
            }
            await context.SaveChangesAsync();

            var screens = await context.Set<PermissionScreen>().ToDictionaryAsync(s => s.Code);
            foreach (var moduleDefinition in catalog.Modules)
            {
                foreach (var definition in moduleDefinition.Screens)
                {
                    if (!screens.TryGetValue(definition.Code, out var screen))
                    {
                        screen = new PermissionScreen { Code = definition.Code };
                        context.Add(screen);
                        screens[screen.Code] = screen;
                    }

                    screen.ModuleId = modules[moduleDefinition.ModuleCode].Id;
                    screen.NameAr = definition.NameAr;
                    screen.NameEn = definition.NameEn;
                    screen.SortOrder = definition.SortOrder;
                }
            }
            await context.SaveChangesAsync();

            var permissions = await context.Set<Permission>().ToDictionaryAsync(p => p.Code);
            var created = new List<(Permission Permission, IReadOnlyList<SeedPermissionCategory> Categories)>();
            foreach (var definition in catalog.AllPermissions)
            {
                if (!permissions.TryGetValue(definition.Code, out var permission))
                {
                    permission = new Permission { Code = definition.Code };
                    context.Add(permission);
                    created.Add((permission, definition.Definition.SeedCategories ?? []));
                }

                permission.ScreenId = screens[definition.ScreenCode].Id;
                permission.Action = definition.Definition.Action;
                permission.IsSensitive = definition.Definition.IsSensitive;
                permission.IsBaseline = definition.Definition.IsBaseline;
            }
            await context.SaveChangesAsync();

            var categoryIds = (await context.Set<PermissionCategory>().Select(c => c.Id).ToListAsync()).ToHashSet();
            context.AddRange(created
                .SelectMany(item => item.Categories
                    .Where(category => categoryIds.Contains((int)category))
                    .Select(category => new CategoryPermission { CategoryId = (int)category, PermissionId = item.Permission.Id })));
            await context.SaveChangesAsync();

            var catalogCodes = catalog.AllPermissions.Select(p => p.Code).ToHashSet();
            var orphans = permissions.Keys.Where(code => !catalogCodes.Contains(code)).ToList();
            if (orphans.Count > 0)
            {
                Console.WriteLine($"[Seed] WARNING: {orphans.Count} permission(s) exist in the database " +
                    $"but are no longer declared in code: {string.Join(", ", orphans)}");
            }
        }

        /// <summary>
        /// Upserts the system accounts by <c>SystemCode</c> (contract M3 §1.3). A new database gets all
        /// of them with their fixed ids (old services still use ids 8 and 10); an existing one gets the
        /// missing ones under their system parent, with the contract's code when it is free. An existing
        /// system account is never changed here, so a name edited on screen 39 sticks.
        /// </summary>
        private static async Task SeedAccountsAsync(AppDbContext context)
        {
            if (!await context.Accounts.AnyAsync())
            {
                await InsertWithFixedIdsAsync(context, SystemAccountSeeds.All.Select(seed => NewSystemAccount(seed, seed.Id, parentId: seed.Parent is { } parent
                    ? SystemAccountSeeds.All.Single(p => p.SystemCode == parent).Id
                    : null, seed.Code)).ToList());
                return;
            }

            var existing = await context.Accounts
                .Where(a => a.SystemCode != null)
                .Select(a => new { a.Id, SystemCode = a.SystemCode!.Value, a.AccountCode })
                .ToDictionaryAsync(a => a.SystemCode);

            foreach (var seed in SystemAccountSeeds.All.Where(seed => !existing.ContainsKey(seed.SystemCode)))
            {
                var parent = existing[seed.Parent!.Value];
                var code = seed.Code;
                if (await context.Accounts.AnyAsync(a => a.AccountCode == code))
                {
                    var siblings = await context.Accounts.Where(a => a.ParentAccountId == parent.Id).Select(a => a.AccountCode).ToListAsync();
                    code = Application.Common.AccountCodes.NextChildCode(parent.AccountCode, siblings);
                }

                var account = NewSystemAccount(seed, id: 0, parent.Id, code);
                context.Accounts.Add(account);
                await context.SaveChangesAsync();
                existing[seed.SystemCode] = new { account.Id, SystemCode = seed.SystemCode, account.AccountCode };
                Console.WriteLine($"[Seed] system account {code} {seed.NameAr} added.");
            }
        }

        private static ChartOfAccounts NewSystemAccount(SystemAccountSeed seed, int id, int? parentId, string code) => new()
        {
            Id = id,
            AccountCode = code,
            CodeSortKey = Application.Common.AccountCodes.SortKey(code),
            NameAr = seed.NameAr,
            NameEn = seed.NameEn,
            Type = seed.Type,
            Kind = seed.Kind,
            ParentAccountId = parentId,
            IsLeaf = !seed.IsParent,
            IsActive = true,
            IsSystemAccount = true,
            SystemCode = seed.SystemCode
        };

        private static async Task InsertWithFixedIdsAsync(AppDbContext context, IReadOnlyList<ChartOfAccounts> accounts)
        {
            await context.Database.OpenConnectionAsync();
            try
            {
                await using var transaction = await context.Database.BeginTransactionAsync();
                await context.Database.ExecuteSqlRawAsync("SET IDENTITY_INSERT Accounts ON");
                context.Accounts.AddRange(accounts);
                await context.SaveChangesAsync();
                await context.Database.ExecuteSqlRawAsync("SET IDENTITY_INSERT Accounts OFF");
                await transaction.CommitAsync();
            }
            finally
            {
                await context.Database.CloseConnectionAsync();
            }
        }

        private static async Task SeedBillDiscountsAsync(AppDbContext context)
        {
            if (context.BillDiscounts.Any())
                return;

            context.BillDiscounts.Add(new Domain.Entities.Invoices.Billdiscounts
            {
                FirstDiscount = 5,
                SecondDiscount = 5,
                ThirdDiscount = 5
            });
            await context.SaveChangesAsync();
        }

        private static async Task SeedCouponsAsync(AppDbContext context)
        {
            if (context.CopounGeneralSetting.Any())
                return;

            context.CopounGeneralSetting.AddRange(
                new List<Copoun>
                {
                    new()
                    {
                        CopounDesc = "60 كاش",
                        CopounPaiedType = TypeOfCopon.Cash,
                        IsActive = true,
                        PaiedCash = 60,
                        PointsToCollectCopoun = 60,
                        Stars = 0
                    },
                    new()
                    {
                        CopounDesc = "  كاش 50 + 10 نجوم",
                        CopounPaiedType = TypeOfCopon.Cash,
                        IsActive = true,
                        PaiedCash = 50,
                        PointsToCollectCopoun = 60,
                        Stars = 10
                    }
                }
            );
            await context.SaveChangesAsync();
        }

    }
}