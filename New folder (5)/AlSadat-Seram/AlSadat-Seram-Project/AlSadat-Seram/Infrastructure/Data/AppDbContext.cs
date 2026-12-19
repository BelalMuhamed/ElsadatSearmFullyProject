using Domain.Common;
using Domain.Entities;
using Domain.Entities.Approvals;
using Domain.Entities.Notifications;
using Domain.Entities.Audit;
using Domain.Entities.Authorization;
using Domain.Entities.copounModel;
using Domain.Entities.Finance;
using Domain.Entities.Numbering;
using Domain.Entities.Printing;
using Domain.Entities.Files;
using Domain.Entities.HR;
using Domain.Entities.Invoices;
using Domain.Entities.Transactions;
using Domain.Entities.Users;
using Domain.Enums;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Domain.Entities.Commonitems;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Domain.Entities.Settings;
using Infrastructure.Data.Configurations;
using Microsoft.EntityFrameworkCore;
using System.Reflection.Emit;


namespace Infrastructure.Data
{
    /// <summary>The application database. Identity keeps users only — roles are gone (D63, D69).</summary>
    public class AppDbContext(DbContextOptions<AppDbContext> options) : IdentityUserContext<ApplicationUser>(options)
    {
        #region HR       
        public DbSet<CollectionRepresentiveRate> CollectionRepresentiveRates { get; set; }
        public DbSet<CoponCollectionRepresentiveRate> CoponCollectionRepresentiveRates { get; set; }
        public DbSet<EmployeeAttendance> EmployeeAttendance { get; set; }
        public DbSet<PublicHoliday> PublicHoliday { get; set; }
        public DbSet<RepresentativeAttendance> RepresentativeAttendance { get; set; }
        public DbSet<EmployeeBonus> EmployeeBonu { get; set; }
        public DbSet<EmployeeLeaveBalance> EmployeeLeaveBalance { get; set; }
        public DbSet<EmployeeLeaveRequest> EmployeeLeaveRequest { get; set; }
        public DbSet<EmployeeLoan> EmployeeLoan { get; set; }
        public DbSet<EmployeeLoanPayments> EmployeeLoanPayment { get; set; }
        public DbSet<LeaveType> LeaveType { get; set; }
        public DbSet<Payroll> Payroll { get; set; }
        public DbSet<PayrollDeductions> PayrollDeduction { get; set; }
        #endregion
        #region Invoices
        public DbSet<CompanyExpensesInvoices> CompanyExpensesInvoices { get; set; }
        public DbSet<PurchaseInvoice> PurchaseInvoice { get; set; }
        public DbSet<PurchaseInvoiceItems> PurchaseInvoiceItems { get; set; }
        public DbSet<SalesInvoiceItems> SalesInvoiceItems { get; set; }
        public DbSet<SalesInvoices> SalesInvoices { get; set; }
        #endregion
        #region Transactions
        public DbSet<PointTransactions> PointTransactions { get; set; }
        public DbSet<RepresentativeCashTransactions> RepresentativeCashTransactions { get; set; }
        #endregion
        #region Users
        public DbSet<Distributor_Merchant_Agent> Distributors_MerchantsAndAgents { get; set; }
        public DbSet<Employee> Employee { get; set; }
        //public DbSet<Plumbers> Plumbers { get; set; }
        public DbSet<Plumber> Plumbers { get; set; }
        public DbSet<Representatives> Representatives { get; set; }
        public DbSet<RefreshToken> RefreshTokens { get; set; }
        public DbSet<Notification> Notifications { get; set; }
        public DbSet<NotificationMute> NotificationMutes { get; set; }
        #endregion
       
        public DbSet<City> City { get; set; }

        public DbSet<CompanyProfile> CompanyProfiles { get; set; }
        public DbSet<Department> Department { get; set; }
        public DbSet<Governrate> Governrate { get; set; }
        public DbSet<PreviewItems> PreviewItems { get; set; }
        public DbSet<Previews> Previews { get; set; }
        public DbSet<Products> Products { get; set; }
        public DbSet<SpecialRepresentiveCity> SpecialRepresentiveCity { get; set; }
        public DbSet<WarrantCertificates> WarrantCertificates { get; set; }
        public DbSet<Copoun> CopounGeneralSetting { get; set; }
        public DbSet<Billdiscounts> BillDiscounts { get; set; }
        public DbSet<Stock> Stocks { get; set; }
        public DbSet<StockMovement> StockMovements { get; set; }
        public DbSet<Warehouse> Warehouses { get; set; }
        public DbSet<WarehouseKeeper> WarehouseKeepers { get; set; }
        public DbSet<ProductCategory> ProductCategories { get; set; }
        public DbSet<StockTransfer> StockTransfers { get; set; }
        public DbSet<StockTransferRequest> StockTransferRequests { get; set; }
        public DbSet<StockCount> StockCounts { get; set; }
        public DbSet<StockCountLine> StockCountLines { get; set; }
        public DbSet<JournalEntries> journalEntries { get; set; }
        public DbSet<JournalEntryDetails> journalEntriesDetails { get; set; }
        public DbSet<Supplier> Suppliers { get; set; }
        public DbSet<ChartOfAccounts> Accounts { get; set; }
        public DbSet<Domain.Entities.Authorization.Module> Modules { get; set; }
        public DbSet<PermissionScreen> PermissionScreens { get; set; }
        public DbSet<Domain.Entities.Authorization.Permission> Permissions { get; set; }
        public DbSet<PermissionCategory> PermissionCategories { get; set; }
        public DbSet<CategoryPermission> CategoryPermissions { get; set; }
        public DbSet<UserPermissionOverride> UserPermissionOverrides { get; set; }
        public DbSet<UserPreferences> UserPreferences { get; set; }
        public DbSet<Domain.Entities.Auth.AuthAuditLog> AuthAuditLogs { get; set; }
        public DbSet<AuditEntry> AuditEntries { get; set; }
        public DbSet<ApprovalRequest> ApprovalRequests { get; set; }
        public DbSet<DocumentSequence> DocumentSequences { get; set; }
        public DbSet<PrintLog> PrintLogs { get; set; }
        public DbSet<Attachment> Attachments { get; set; }

        public DbSet<SalesInvoiceItemStoresQuantities> SalesInvoiceItemStoresQuantities { get; set; }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            // ── ApplicationUser: phone required+unique, full name bounded ──────
            builder.Entity<ApplicationUser>()
                .Property(u => u.PhoneNumber)
                .HasMaxLength(20)
                .IsRequired();

            builder.Entity<ApplicationUser>()
                .HasIndex(u => u.PhoneNumber)
                .IsUnique();

            builder.Entity<ApplicationUser>()
                .Property(u => u.FullName)
                .HasMaxLength(200)
                .IsRequired();

            // ── ApplicationUser: type, status, category, last login (contract M1 §1.1) ──
            builder.Entity<ApplicationUser>(user =>
            {
                user.Property(u => u.UserType).HasConversion<byte>().HasDefaultValue(UserType.Employee);
                user.Property(u => u.Status).HasConversion<byte>().HasDefaultValue(UserStatus.Active);
                user.Property(u => u.SuspendedReason).HasMaxLength(ApplicationUser.SuspendedReasonMaxLength);
                user.Property(u => u.SuspendedBy).HasMaxLength(450);
                user.Property(u => u.LastLoginClient).HasConversion<byte?>();
                user.HasIndex(u => new { u.UserType, u.Status });
                user.HasOne(u => u.PermissionCategory)
                    .WithMany()
                    .HasForeignKey(u => u.PermissionCategoryId)
                    .OnDelete(DeleteBehavior.NoAction);
            });

            // ── Employee / Representatives: enforce true 1:1 with ApplicationUser (D-1) ─
            builder.Entity<Domain.Entities.Users.Employee>()
                .HasIndex(e => e.UserId)
                .IsUnique();

            builder.Entity<Domain.Entities.Users.Representatives>()
                .HasIndex(r => r.UserId)
                .IsUnique();

            // ── RefreshTokens: new shape ─────────────────────────────────────────
            builder.Entity<RefreshToken>()
                .HasIndex(t => t.TokenHash)
                .IsUnique();

            builder.Entity<RefreshToken>()
                .HasIndex(t => t.FamilyId);

            builder.Entity<RefreshToken>()
                .HasOne(t => t.ReplacedByToken)
                .WithMany()
                .HasForeignKey(t => t.ReplacedByTokenId)
                .OnDelete(DeleteBehavior.NoAction);

            // ── AuthAuditLog ─────────────────────────────────────────────────────
            builder.Entity<Domain.Entities.Auth.AuthAuditLog>()
                .HasIndex(a => new { a.UserId, a.OccurredAt });

            builder.Entity<Domain.Entities.Auth.AuthAuditLog>()
                .HasOne(a => a.User)
                .WithMany()
                .HasForeignKey(a => a.UserId)
                .OnDelete(DeleteBehavior.NoAction);

            builder.Entity<Domain.Entities.Auth.AuthAuditLog>()
                .HasOne(a => a.ActorUser)
                .WithMany()
                .HasForeignKey(a => a.ActorUserId)
                .OnDelete(DeleteBehavior.NoAction);
           
            builder.Entity<Stock>()
                .HasKey(x => new { x.WarehouseId, x.ProductId });

            builder.Entity<Distributor_Merchant_Agent>().HasNoKey();

            builder.Entity<Previews>()
                .HasOne(p => p.WarrantCertificate)
                .WithOne(w => w.Previews)
                .HasForeignKey<WarrantCertificates>(w => w.PreviewId);

            builder.Entity<Distributor_Merchant_Agent>()
                .HasKey(dm => dm.UserId);

            base.OnModelCreating(builder);

            // ======== إصلاح مشكلة Multiple Cascade Paths ========
            builder.Entity<Previews>()
                .HasOne(p => p.Merchant)
                .WithMany()
                .HasForeignKey(p => p.MerchantID)
                .OnDelete(DeleteBehavior.Restrict); // تغيير من Cascade إلى Restrict

            builder.Entity<Previews>()
                .HasOne(p => p.Plumber)
                .WithMany()
                .HasForeignKey(p => p.PlumberID)
                .OnDelete(DeleteBehavior.Restrict); // تغيير من Cascade إلى Restrict

            builder.Entity<Previews>()
                .HasOne(p => p.Representative)
                .WithMany()
                .HasForeignKey(p => p.RepresentativeID)
                .OnDelete(DeleteBehavior.Restrict); 
            builder.Entity<Previews>()
                .HasOne(p => p.City)
                .WithMany(c => c.Previews)
                .HasForeignKey(p => p.CityID)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<Employee>()
               .Property(e => e.EmployeeCode)
               .HasMaxLength(150);

            // ======== إصلاح الخانات العشرية ========

            // 1. جدول JournalEntryDetails
            builder.Entity<JournalEntryDetails>()
                .Property(j => j.Debit)
                .HasColumnType("decimal(18,2)");

            builder.Entity<JournalEntryDetails>()
                .Property(j => j.Credit)
                .HasColumnType("decimal(18,2)");

            // 2. جدول CollectionRepresentiveRate
            builder.Entity<CollectionRepresentiveRate>()
                .Property(c => c.Precentage)
                .HasColumnType("decimal(5,2)"); // نسبة مئوية (5,2) تكفي

            // 3. جدول EmployeeBonus
            builder.Entity<EmployeeBonus>()
                .Property(e => e.BonusAmount)
                .HasColumnType("decimal(18,2)");

            // 4. جدول EmployeeLeaveBalance
            builder.Entity<EmployeeLeaveBalance>()
                .Property(e => e.OpeningBalance)
                .HasColumnType("decimal(6,2)"); // أيام عادية تكفي 6,2

            builder.Entity<EmployeeLeaveBalance>()
                .Property(e => e.Accrued)
                .HasColumnType("decimal(6,2)");

            builder.Entity<EmployeeLeaveBalance>()
                .Property(e => e.Used)
                .HasColumnType("decimal(6,2)");

            builder.Entity<EmployeeLeaveBalance>()
                .Property(e => e.Remaining)
                .HasColumnType("decimal(6,2)");

            // 5. جدول EmployeeLeaveRequest
            builder.Entity<EmployeeLeaveRequest>()
                .Property(e => e.DaysRequested)
                .HasColumnType("decimal(6,2)");

            // 7. جدول Distributor_Merchant_Agent
            builder.Entity<Distributor_Merchant_Agent>()
                .Property(d => d.FirstSpecialDiscount)
                .HasColumnType("decimal(5,2)");

            builder.Entity<Distributor_Merchant_Agent>()
                .Property(d => d.SecondSpecialDiscount)
                .HasColumnType("decimal(5,2)");

            builder.Entity<Distributor_Merchant_Agent>()
                .Property(d => d.ThirdSpecialDiscount)
                .HasColumnType("decimal(5,2)");

            // 8. جدول EmployeeLoan (تأكد من وجود هذه الإصلاحات)
            builder.Entity<EmployeeLoan>()
                .Property(e => e.LoanAmount)
                .HasColumnType("decimal(18,2)");

            builder.Entity<EmployeeLoan>()
                .Property(e => e.InstallmentAmount)
                .HasColumnType("decimal(18,2)");

            builder.Entity<EmployeeLoan>()
                .Property(e => e.RemainingAmount)
                .HasColumnType("decimal(18,2)");

            builder.Entity<EmployeeLoan>()
                .Property(e => e.PaidAmount)
                .HasColumnType("decimal(18,2)");

            // 9. جدول EmployeeLoanPayments
            builder.Entity<EmployeeLoanPayments>()
                .Property(e => e.PaymentAmount)
                .HasColumnType("decimal(18,2)");

            builder.Entity<EmployeeLoanPayments>()
                .Property(e => e.RemainingAmount)
                .HasColumnType("decimal(18,2)");

            // 10. إصلاح مشكلة الواجهة بين WarrantCertificates و Previews
            builder.Entity<WarrantCertificates>()
                .HasOne(w => w.Previews)
                .WithOne(p => p.WarrantCertificate)
                .HasForeignKey<WarrantCertificates>(w => w.PreviewId)
                .OnDelete(DeleteBehavior.Cascade);

            // ======== إصلاح مشكلة Employees (لو في علاقات) ========
            builder.Entity<Employee>()
                .HasOne(e => e.Manager)
                .WithMany()
                .HasForeignKey(e => e.ManagerEmployeeCode)
                .OnDelete(DeleteBehavior.Restrict); // لمنع Cascade Paths

            builder.Entity<Employee>()
                .HasOne(e => e.Department)
                .WithMany()
                .HasForeignKey(e => e.DepartmentID)
                .OnDelete(DeleteBehavior.Restrict);

            // ======== إصلاح مشكلة Plumbers (لأنها HasNoKey) ========
     

            builder.Entity<Supplier>(e =>
            {
                e.Property(s => s.Name)
                    .IsRequired()
                    .HasMaxLength(200);

                e.Property(s => s.phoneNumbers)
                    .IsRequired()
                    .HasMaxLength(50);

                e.Property(s => s.address)
                    .HasMaxLength(500);

                // cityId is NULLABLE → the supplier can exist without a city.
                // Relationship: many suppliers → optional one city.
                // OnDelete = Restrict so deleting a city never cascades into suppliers.
                e.HasOne(s => s.city)
                 .WithMany()
                 .HasForeignKey(s => s.cityId)
                 .IsRequired(false)
                 .OnDelete(DeleteBehavior.Restrict);

                // Performance: these columns are filtered/sorted on in GetAllSuppliers
                e.HasIndex(s => s.Name);
                e.HasIndex(s => s.phoneNumbers);
                e.HasIndex(s => s.IsDeleted);
                e.HasIndex(s => s.cityId);
            });
            builder.Entity<Plumber>(e =>
            {
                e.Property(p => p.Name).IsRequired().HasMaxLength(200);
                e.Property(p => p.phoneNumbers).IsRequired().HasMaxLength(50);
                e.Property(p => p.address).HasMaxLength(500);
                e.Property(p => p.LicenseNumber).HasMaxLength(50);
                e.Property(p => p.Specialty).HasMaxLength(100);

                // Many plumbers → optional one city, same convention as Supplier.
                e.HasOne(p => p.city)
                 .WithMany()
                 .HasForeignKey(p => p.cityId)
                 .IsRequired(false)
                 .OnDelete(DeleteBehavior.Restrict);

                // Performance: filtered/sorted columns
                e.HasIndex(p => p.Name);
                e.HasIndex(p => p.phoneNumbers);
                e.HasIndex(p => p.IsDeleted);
                e.HasIndex(p => p.cityId);

                // Filtered unique index on LicenseNumber for ACTIVE plumbers only.
                // LicenseNumber is nullable — many plumbers can have NULL — but two
                // ACTIVE plumbers must never share the same non-null license number.
                // The service-level duplicate guard is the primary defence; this DB
                // constraint catches concurrent inserts that race past that guard.
                e.HasIndex(p => p.LicenseNumber)
                 .IsUnique()
                 .HasFilter("[LicenseNumber] IS NOT NULL AND [IsDeleted] = 0")
                 .HasDatabaseName("IX_Plumbers_LicenseNumber_ActiveUnique");
            });


            builder.Entity<JournalEntries>()
               .HasIndex(j => j.ReferenceNo)
               .HasDatabaseName("IX_JournalEntries_ReferenceNo");
            builder.Entity<ChartOfAccounts>()
    .HasIndex(x => x.AccountCode)
    .HasDatabaseName("IX_ChartOfAccounts_AccountCode");
            builder.Entity<ChartOfAccounts>()
 .HasIndex(x => x.UserId)
 .HasDatabaseName("IX_ChartOfAccounts_UserId");

            ConfigureAuditEntries(builder);
            ConfigureRegions(builder);
            ConfigureCompanyProfile(builder);
            ConfigureLeaveTypesAndHolidays(builder);
            builder.Entity<Department>(department =>
            {
                ConfigureReference(department);
                department.HasIndex(d => d.NameAr).IsUnique();
            });
            ConfigureDocumentSequences(builder);
            ConfigureJournalPosting(builder);
            ConfigureApprovals(builder);
            ConfigureNotifications(builder);
            ConfigurePrintLogs(builder);
            ConfigureAttachments(builder);
            ConfigureInventory(builder);
            ConfigurePermissionCatalog(builder);
            builder.ApplyConfiguration(new ChartOfAccountsConfiguration());
            PartyAccountLinks.Configure(builder);

            // Keep last: it must see every relationship configured above.
            DisableDatabaseCascades(builder);
        }

        /// <summary>
        /// Document number counters (F4, D31–D34): the type is the key (no identity), one seeded row per
        /// <see cref="DocumentType"/>. <c>DocumentNumberService</c> updates the row with raw SQL, so the
        /// table and column names are fixed here.
        /// </summary>
        private static void ConfigureDocumentSequences(ModelBuilder builder)
        {
            builder.Entity<DocumentSequence>(sequence =>
            {
                sequence.ToTable("DocumentSequences");
                sequence.HasKey(s => s.DocumentType);
                sequence.Property(s => s.DocumentType).ValueGeneratedNever();
                sequence.Property(s => s.Prefix).HasMaxLength(DocumentSequence.PrefixMaxLength);
                sequence.HasData(DocumentSequence.Defaults);
            });
        }

        /// <summary>
        /// Journal entries written by the posting engine (F6, D35–D38): the human number, the source
        /// document, and the reversal link. A filtered unique index on <c>ReversalOfEntryId</c> makes
        /// a second reversal of the same entry impossible even when two requests race.
        /// </summary>
        /// <summary>
        /// Stored files (F11, D8): read by owner, newest first. No foreign key to the owner (any table can own
        /// files); the owning module checks the owner before every call.
        /// </summary>
        /// <summary>
        /// Product categories, products and warehouses (contract M4 §1.2–§1.4): unique Arabic names, a
        /// unique product code, and at most one default warehouse (filtered unique index).
        /// </summary>
        private static void ConfigureInventory(ModelBuilder builder)
        {
            builder.Entity<ProductCategory>(category =>
            {
                ConfigureReference(category);
                category.HasIndex(c => c.NameAr).IsUnique();
            });

            builder.Entity<Products>(product =>
            {
                ConfigureReference(product);
                product.Property(p => p.NameAr).IsRequired();
                product.HasIndex(p => p.NameAr).IsUnique();
                product.Property(p => p.Code).HasMaxLength(Domain.Entities.Products.CodeMaxLength).IsRequired();
                product.HasIndex(p => p.Code).IsUnique();
                product.HasOne(p => p.Category).WithMany().HasForeignKey(p => p.CategoryId).OnDelete(DeleteBehavior.NoAction);
            });

            builder.Entity<Warehouse>(warehouse =>
            {
                warehouse.ToTable("Warehouses");
                warehouse.Property(w => w.NameAr).HasMaxLength(ILocalizedName.MaxLength).IsRequired();
                warehouse.Property(w => w.NameEn).HasMaxLength(ILocalizedName.MaxLength);
                warehouse.HasIndex(w => w.NameAr).IsUnique();
                warehouse.HasIndex(w => w.IsDefault).IsUnique().HasFilter("[IsDefault] = 1");
                warehouse.Property(w => w.Status).HasDefaultValue(WarehouseStatus.Active);
            });

            builder.Entity<WarehouseKeeper>(keeper =>
            {
                keeper.ToTable("WarehouseKeepers");
                keeper.HasKey(k => new { k.WarehouseId, k.UserId });
                keeper.HasOne(k => k.Warehouse).WithMany(w => w.Keepers).HasForeignKey(k => k.WarehouseId);
                keeper.HasOne(k => k.User).WithMany().HasForeignKey(k => k.UserId).OnDelete(DeleteBehavior.NoAction);
            });

            builder.Entity<StockMovement>(movement =>
            {
                movement.ToTable("StockMovements");
                movement.Property(m => m.Quantity).HasColumnType("decimal(18,3)");
                movement.Property(m => m.BalanceAfter).HasColumnType("decimal(18,3)");
                movement.Property(m => m.UnitCost).HasColumnType("money");
                movement.Property(m => m.AvgCostAfter).HasColumnType("money");
                movement.Property(m => m.SourceNumber).HasMaxLength(StockMovement.SourceNumberMaxLength).IsRequired();
                movement.Property(m => m.CreatedByUserId).HasMaxLength(450);
                movement.Property(m => m.CreatedByName).HasMaxLength(StockMovement.CreatedByNameMaxLength);
                movement.HasOne(m => m.Product).WithMany().HasForeignKey(m => m.ProductId).OnDelete(DeleteBehavior.NoAction);
                movement.HasOne(m => m.Warehouse).WithMany().HasForeignKey(m => m.WarehouseId).OnDelete(DeleteBehavior.NoAction);
                movement.HasOne(m => m.CounterpartWarehouse).WithMany().HasForeignKey(m => m.CounterpartWarehouseId).OnDelete(DeleteBehavior.NoAction);
                // The stock card pages a (product, warehouse) by id; a document finds its movements by source.
                movement.HasIndex(m => new { m.ProductId, m.WarehouseId, m.Id });
                movement.HasIndex(m => new { m.SourceType, m.SourceId });
            });

            // Transfers (contract M4 §1.8): one line per product.
            builder.Entity<StockTransfer>(transfer =>
            {
                transfer.ToTable("StockTransfers");
                transfer.Property(t => t.Number).HasMaxLength(StockTransfer.NumberMaxLength).IsRequired();
                transfer.HasIndex(t => t.Number).IsUnique();
                transfer.Property(t => t.Note).HasMaxLength(StockTransfer.NoteMaxLength);
                transfer.Property(t => t.CreatedBy).HasMaxLength(450);
                transfer.Property(t => t.UpdatedBy).HasMaxLength(450);
                transfer.HasOne(t => t.FromWarehouse).WithMany().HasForeignKey(t => t.FromWarehouseId).OnDelete(DeleteBehavior.NoAction);
                transfer.HasOne(t => t.ToWarehouse).WithMany().HasForeignKey(t => t.ToWarehouseId).OnDelete(DeleteBehavior.NoAction);
            });

            builder.Entity<StockTransferLine>(line =>
            {
                line.ToTable("StockTransferLines");
                line.HasKey(l => new { l.StockTransferId, l.ProductId });
                line.Property(l => l.Quantity).HasColumnType("decimal(18,3)");
                line.Property(l => l.UnitCost).HasColumnType("money");
                line.HasOne(l => l.StockTransfer).WithMany(t => t.Lines).HasForeignKey(l => l.StockTransferId).OnDelete(DeleteBehavior.NoAction);
                line.HasOne(l => l.Product).WithMany().HasForeignKey(l => l.ProductId).OnDelete(DeleteBehavior.NoAction);
            });

            // Goods asked out of someone else's warehouse (D146); the state is on the ApprovalRequest.
            builder.Entity<StockTransferRequest>(request =>
            {
                request.ToTable("StockTransferRequests");
                request.Property(r => r.CreatedBy).HasMaxLength(450);
                request.Property(r => r.UpdatedBy).HasMaxLength(450);
                request.HasIndex(r => r.CreatedBy);
                request.HasOne(r => r.FromWarehouse).WithMany().HasForeignKey(r => r.FromWarehouseId).OnDelete(DeleteBehavior.NoAction);
                request.HasOne(r => r.ToWarehouse).WithMany().HasForeignKey(r => r.ToWarehouseId).OnDelete(DeleteBehavior.NoAction);
                request.HasOne(r => r.StockTransfer).WithMany().HasForeignKey(r => r.StockTransferId).OnDelete(DeleteBehavior.NoAction);
            });

            builder.Entity<StockTransferRequestLine>(line =>
            {
                line.ToTable("StockTransferRequestLines");
                line.HasKey(l => new { l.StockTransferRequestId, l.ProductId });
                line.Property(l => l.Quantity).HasColumnType("decimal(18,3)");
                line.Property(l => l.ApprovedQuantity).HasColumnType("decimal(18,3)");
                line.HasOne(l => l.StockTransferRequest).WithMany(r => r.Lines).HasForeignKey(l => l.StockTransferRequestId).OnDelete(DeleteBehavior.NoAction);
                line.HasOne(l => l.Product).WithMany().HasForeignKey(l => l.ProductId).OnDelete(DeleteBehavior.NoAction);
            });

            // Stock counts (contract M4 §1.9): one running count per warehouse, one line per product.
            builder.Entity<StockCount>(count =>
            {
                count.ToTable("StockCounts");
                count.Property(c => c.Number).HasMaxLength(StockCount.NumberMaxLength).IsRequired();
                count.HasIndex(c => c.Number).IsUnique();
                count.HasIndex(c => c.WarehouseId).IsUnique().HasFilter("[Status] = 1").HasDatabaseName("IX_StockCounts_WarehouseId_Running");
                count.Property(c => c.StartedBy).HasMaxLength(450);
                count.Property(c => c.ApprovedBy).HasMaxLength(450);
                count.Property(c => c.CancelledBy).HasMaxLength(450);
                count.Property(c => c.CancelReason).HasMaxLength(StockCount.CancelReasonMaxLength);
                count.Property(c => c.CreatedBy).HasMaxLength(450);
                count.Property(c => c.UpdatedBy).HasMaxLength(450);
                count.HasOne(c => c.Warehouse).WithMany().HasForeignKey(c => c.WarehouseId).OnDelete(DeleteBehavior.NoAction);
                count.HasOne(c => c.JournalEntry).WithMany().HasForeignKey(c => c.JournalEntryId).OnDelete(DeleteBehavior.NoAction);
            });

            builder.Entity<StockCountLine>(line =>
            {
                line.ToTable("StockCountLines");
                line.HasKey(l => new { l.StockCountId, l.ProductId });
                line.Property(l => l.BookQuantity).HasColumnType("decimal(18,3)");
                line.Property(l => l.CountedQuantity).HasColumnType("decimal(18,3)");
                line.Property(l => l.UnitCost).HasColumnType("money");
                line.Property(l => l.Note).HasMaxLength(StockCountLine.NoteMaxLength);
                line.HasOne(l => l.StockCount).WithMany(c => c.Lines).HasForeignKey(l => l.StockCountId).OnDelete(DeleteBehavior.NoAction);
                line.HasOne(l => l.Product).WithMany().HasForeignKey(l => l.ProductId).OnDelete(DeleteBehavior.NoAction);
            });
        }

        private static void ConfigureAttachments(ModelBuilder builder)
        {
            builder.Entity<Attachment>(attachment =>
            {
                attachment.Property(a => a.Id).ValueGeneratedNever();
                attachment.Property(a => a.OwnerType).HasMaxLength(Attachment.OwnerTypeMaxLength).IsRequired();
                attachment.Property(a => a.OwnerId).HasMaxLength(Attachment.OwnerIdMaxLength).IsRequired();
                attachment.Property(a => a.FileName).HasMaxLength(Attachment.FileNameMaxLength).IsRequired();
                attachment.Property(a => a.ContentType).HasMaxLength(Attachment.ContentTypeMaxLength).IsRequired();
                attachment.Property(a => a.StorageKey).HasMaxLength(Attachment.StorageKeyMaxLength).IsRequired();
                attachment.Property(a => a.CreatedBy).HasMaxLength(450);
                attachment.Property(a => a.UpdatedBy).HasMaxLength(450);

                attachment.HasIndex(a => new { a.OwnerType, a.OwnerId, a.CreatedAt });
                attachment.HasIndex(a => a.StorageKey).IsUnique();
            });
        }

        /// <summary>
        /// Print history (F12): «آخر طباعة» reads by document, the last paper size by (user, form).
        /// </summary>
        private static void ConfigurePrintLogs(ModelBuilder builder)
        {
            builder.Entity<PrintLog>(log =>
            {
                log.Property(p => p.Template).HasConversion<byte>();
                log.Property(p => p.DocumentType).HasConversion<byte>();
                log.Property(p => p.PaperSize).HasConversion<byte>();
                log.Property(p => p.PrintedBy).HasMaxLength(450).IsRequired();
                log.Property(p => p.PrintedByName).HasMaxLength(PrintLog.UserNameMaxLength);

                log.HasOne<ApplicationUser>()
                    .WithMany()
                    .HasForeignKey(p => p.PrintedBy)
                    .OnDelete(DeleteBehavior.NoAction);

                log.HasIndex(p => new { p.DocumentType, p.DocumentId, p.PrintedAt });
                log.HasIndex(p => new { p.PrintedBy, p.Template, p.PrintedAt });
            });
        }

        /// <summary>
        /// Notifications (F8, D5, D43, D44): the bell reads a user's newest first and counts the unread
        /// ones (filtered index); a mute is one row per (user, type).
        /// </summary>
        private static void ConfigureNotifications(ModelBuilder builder)
        {
            builder.Entity<Notification>(notification =>
            {
                notification.Property(n => n.Type).HasConversion<byte>();
                notification.Property(n => n.RecipientId).HasMaxLength(450).IsRequired();
                notification.Property(n => n.MessageKey).HasMaxLength(Notification.MessageKeyMaxLength).IsRequired();
                notification.Property(n => n.Args).HasMaxLength(Notification.ArgsMaxLength);
                notification.Property(n => n.LinkKind).HasMaxLength(Notification.LinkKindMaxLength);
                notification.Property(n => n.LinkId).HasMaxLength(Notification.LinkIdMaxLength);

                notification.HasOne<ApplicationUser>()
                    .WithMany()
                    .HasForeignKey(n => n.RecipientId)
                    .OnDelete(DeleteBehavior.NoAction);
                notification.HasOne<ApprovalRequest>()
                    .WithMany()
                    .HasForeignKey(n => n.ApprovalRequestId)
                    .OnDelete(DeleteBehavior.NoAction);

                notification.HasIndex(n => new { n.RecipientId, n.CreatedAt });
                notification.HasIndex(n => n.RecipientId)
                    .HasFilter("[ReadAt] IS NULL")
                    .HasDatabaseName("IX_Notifications_RecipientId_Unread");
            });

            builder.Entity<NotificationMute>(mute =>
            {
                mute.HasKey(m => new { m.UserId, m.Type });
                mute.Property(m => m.Type).HasConversion<byte>();
                mute.Property(m => m.UserId).HasMaxLength(450);
                mute.HasOne<ApplicationUser>()
                    .WithMany()
                    .HasForeignKey(m => m.UserId)
                    .OnDelete(DeleteBehavior.NoAction);
            });
        }

        /// <summary>
        /// The permission catalog (contract M1 §1.2): module → screen → permission, each with a stable
        /// unique code, one permission per (screen, action); and the categories (§1.4). The catalog is
        /// fixed for the whole system (D71), so none of its links cascade in the database.
        /// </summary>
        private static void ConfigurePermissionCatalog(ModelBuilder builder)
        {
            builder.Entity<Domain.Entities.Authorization.Module>(module =>
            {
                module.Property(m => m.Code).HasMaxLength(PermissionScreen.CodeMaxLength);
                module.HasIndex(m => m.Code).IsUnique();
                module.Property(m => m.NameAr).HasMaxLength(ILocalizedName.MaxLength);
                module.Property(m => m.NameEn).HasMaxLength(ILocalizedName.MaxLength);
            });

            builder.Entity<PermissionScreen>(screen =>
            {
                screen.Property(s => s.Code).HasMaxLength(PermissionScreen.CodeMaxLength);
                screen.HasIndex(s => s.Code).IsUnique();
                screen.Property(s => s.NameAr).HasMaxLength(ILocalizedName.MaxLength);
                screen.Property(s => s.NameEn).HasMaxLength(ILocalizedName.MaxLength);
                screen.HasOne(s => s.Module)
                    .WithMany(m => m.Screens)
                    .HasForeignKey(s => s.ModuleId)
                    .OnDelete(DeleteBehavior.NoAction);
            });

            builder.Entity<Domain.Entities.Authorization.Permission>(permission =>
            {
                permission.Property(p => p.Code).HasMaxLength(Domain.Entities.Authorization.Permission.CodeMaxLength);
                permission.HasIndex(p => p.Code).IsUnique();
                permission.Property(p => p.Action).HasConversion<byte>();
                permission.HasIndex(p => new { p.ScreenId, p.Action }).IsUnique();
                permission.HasOne(p => p.Screen)
                    .WithMany(s => s.Permissions)
                    .HasForeignKey(p => p.ScreenId)
                    .OnDelete(DeleteBehavior.NoAction);
            });

            builder.Entity<PermissionCategory>(category =>
            {
                category.Property(c => c.NameAr).HasMaxLength(ILocalizedName.MaxLength);
                category.HasIndex(c => c.NameAr).IsUnique();
                category.Property(c => c.NameEn).HasMaxLength(ILocalizedName.MaxLength);
                category.Property(c => c.Description).HasMaxLength(PermissionCategory.DescriptionMaxLength);
                category.Property(c => c.CreatedBy).HasMaxLength(450);
                category.Property(c => c.UpdatedBy).HasMaxLength(450);
            });

            builder.Entity<CategoryPermission>(link =>
            {
                link.HasKey(l => new { l.CategoryId, l.PermissionId });
                link.HasOne(l => l.Category)
                    .WithMany(c => c.Permissions)
                    .HasForeignKey(l => l.CategoryId)
                    .OnDelete(DeleteBehavior.NoAction);
                link.HasOne(l => l.Permission)
                    .WithMany()
                    .HasForeignKey(l => l.PermissionId)
                    .OnDelete(DeleteBehavior.NoAction);
            });

            builder.Entity<UserPermissionOverride>(row =>
            {
                row.HasKey(o => new { o.UserId, o.PermissionId });
                row.Property(o => o.Kind).HasConversion<byte>();
                row.Property(o => o.ChangedBy).HasMaxLength(450);
                row.HasOne(o => o.User)
                    .WithMany()
                    .HasForeignKey(o => o.UserId)
                    .OnDelete(DeleteBehavior.NoAction);
                row.HasOne(o => o.Permission)
                    .WithMany()
                    .HasForeignKey(o => o.PermissionId)
                    .OnDelete(DeleteBehavior.NoAction);
                row.HasOne<ApprovalRequest>()
                    .WithMany()
                    .HasForeignKey(o => o.ApprovalRequestId)
                    .OnDelete(DeleteBehavior.NoAction);
            });

            // Screen 7's settings (contract M1 §1.5): one row per user, made on the first save.
            builder.Entity<UserPreferences>(row =>
            {
                row.HasKey(p => p.UserId);
                row.Property(p => p.UserId).HasMaxLength(450);
                row.Property(p => p.Language).HasMaxLength(2).IsFixedLength().IsUnicode(false)
                    .HasDefaultValue(Domain.Entities.Users.UserPreferences.DefaultLanguage);
                row.Property(p => p.Theme).HasConversion<byte>();
                row.Property(p => p.Digits).HasConversion<byte>();
                row.Property(p => p.DefaultPaper).HasConversion<byte>();
                row.Property(p => p.LastPaperByDocument).HasMaxLength(Domain.Entities.Users.UserPreferences.LastPaperByDocumentMaxLength);
                row.Property(p => p.DashboardLayout).HasMaxLength(Domain.Entities.Users.UserPreferences.DashboardLayoutMaxLength);
                row.HasOne<ApplicationUser>()
                    .WithOne()
                    .HasForeignKey<UserPreferences>(p => p.UserId)
                    .OnDelete(DeleteBehavior.NoAction);
            });
        }

        /// <summary>
        /// The approvals center (F7, D39–D42): the pending list reads by (Status, Type, CreatedAt), and a
        /// filtered unique index allows one pending request per (Type, SubjectId) even in a race.
        /// </summary>
        private static void ConfigureApprovals(ModelBuilder builder)
        {
            builder.Entity<ApprovalRequest>(request =>
            {
                request.Property(r => r.Type).HasConversion<byte>();
                request.Property(r => r.Status).HasConversion<byte>();
                request.Property(r => r.Reason).HasMaxLength(ApprovalRequest.ReasonMaxLength).IsRequired();
                request.Property(r => r.DecisionReason).HasMaxLength(ApprovalRequest.ReasonMaxLength);
                request.Property(r => r.Payload).HasMaxLength(ApprovalRequest.PayloadMaxLength);
                request.Property(r => r.DecidedBy).HasMaxLength(450);
                request.Property(r => r.CreatedBy).HasMaxLength(450);
                request.Property(r => r.UpdatedBy).HasMaxLength(450);

                request.HasIndex(r => new { r.Status, r.Type, r.CreatedAt });
                request.HasIndex(r => new { r.Type, r.SubjectId })
                    .IsUnique()
                    .HasFilter($"[Status] = {(byte)ApprovalStatus.Pending} AND [SubjectId] IS NOT NULL");
                request.HasIndex(r => new { r.CreatedBy, r.Status });
            });
        }

        private static void ConfigureJournalPosting(ModelBuilder builder)
        {
            builder.Entity<JournalEntries>(entry =>
            {
                entry.Property(e => e.Desc).HasMaxLength(JournalEntries.DescriptionMaxLength);
                entry.Property(e => e.ReferenceNo).HasMaxLength(JournalEntries.ReferenceNoMaxLength);
                entry.Property(e => e.EntryNumber).HasMaxLength(JournalEntries.EntryNumberMaxLength);
                entry.Property(e => e.EntryDate).HasColumnType("date");
                entry.Property(e => e.Status).HasConversion<byte>();
                entry.Property(e => e.ManualType).HasConversion<byte?>();
                entry.Property(e => e.SourceType).HasConversion<byte?>();
                entry.Property(e => e.PostedBy).HasMaxLength(450);
                entry.Property(e => e.CreatedBy).HasMaxLength(450);
                entry.Property(e => e.UpdatedBy).HasMaxLength(450);

                entry.HasIndex(e => e.EntryNumber).IsUnique().HasFilter("[EntryNumber] IS NOT NULL");
                entry.HasIndex(e => new { e.SourceType, e.SourceId });
                entry.HasIndex(e => new { e.Status, e.EntryDate });
                entry.HasIndex(e => e.ReversalOfEntryId).IsUnique().HasFilter("[ReversalOfEntryId] IS NOT NULL");

                entry.HasOne(e => e.ReversalOf)
                    .WithMany()
                    .HasForeignKey(e => e.ReversalOfEntryId)
                    .OnDelete(DeleteBehavior.NoAction);
            });

            builder.Entity<JournalEntryDetails>()
                .Property(d => d.Description)
                .HasMaxLength(JournalEntryDetails.DescriptionMaxLength);
        }

        /// <summary>
        /// The change log (D28–D30): indexes for screen 78's filters (time, user, area, document) and
        /// the append-only trigger, declared so EF Core doesn't use an OUTPUT clause on that table.
        /// </summary>
        /// <summary>Governorates and cities (contract M2 §1.2): two names, unique within their parent.</summary>
        private static void ConfigureRegions(ModelBuilder builder)
        {
            builder.Entity<Governrate>(governorate =>
            {
                ConfigureReference(governorate);
                governorate.HasIndex(g => g.NameAr).IsUnique();
            });
            builder.Entity<City>(city =>
            {
                ConfigureReference(city);
                city.HasIndex(c => new { c.GovernrateId, c.NameAr }).IsUnique();
            });
        }

        /// <summary>The company's details (contract M2 §1.3): one row, always id 1.</summary>
        private static void ConfigureCompanyProfile(ModelBuilder builder)
        {
            builder.Entity<CompanyProfile>(profile =>
            {
                profile.ToTable(nameof(CompanyProfile), table =>
                {
                    table.HasCheckConstraint("CK_CompanyProfile_SingleRow", $"[Id] = {CompanyProfile.SingleId}");
                    table.HasCheckConstraint("CK_CompanyProfile_VatRate", "[VatRate] >= 0 AND [VatRate] <= 100");
                });
                profile.Property(p => p.Id).ValueGeneratedNever();
                profile.Property(p => p.NameAr).HasMaxLength(CompanyProfile.NameMaxLength).IsRequired();
                profile.Property(p => p.NameEn).HasMaxLength(CompanyProfile.NameMaxLength).IsRequired();
                profile.Property(p => p.CommercialRegister).HasMaxLength(CompanyProfile.RegisterMaxLength);
                profile.Property(p => p.TaxCard).HasMaxLength(CompanyProfile.RegisterMaxLength);
                profile.Property(p => p.Address).HasMaxLength(CompanyProfile.LineMaxLength);
                profile.Property(p => p.Phone).HasMaxLength(CompanyProfile.PhoneMaxLength);
                profile.Property(p => p.Phone2).HasMaxLength(CompanyProfile.PhoneMaxLength);
                profile.Property(p => p.InvoiceFooter).HasMaxLength(CompanyProfile.LineMaxLength);
                profile.Property(p => p.VatRate).HasPrecision(5, 2).HasDefaultValue(CompanyProfile.DefaultVatRate);
                profile.Property(p => p.CreatedBy).HasMaxLength(450);
                profile.Property(p => p.UpdatedBy).HasMaxLength(450);
                profile.HasOne<Attachment>().WithMany().HasForeignKey(p => p.LogoAttachmentId).OnDelete(DeleteBehavior.NoAction);
            });
        }

        /// <summary>Leave types and public holidays (contract M2 §1.4, §1.5).</summary>
        private static void ConfigureLeaveTypesAndHolidays(ModelBuilder builder)
        {
            builder.Entity<LeaveType>(leaveType =>
            {
                ConfigureReference(leaveType);
                leaveType.HasIndex(l => l.NameAr).IsUnique();
            });
            builder.Entity<PublicHoliday>(holiday =>
            {
                holiday.ToTable(table => table.HasCheckConstraint("CK_PublicHoliday_Range", "[ToDate] >= [FromDate]"));
                holiday.Property(h => h.NameAr).HasMaxLength(ILocalizedName.MaxLength);
                holiday.Property(h => h.NameEn).HasMaxLength(ILocalizedName.MaxLength);
                holiday.HasIndex(h => new { h.NameAr, h.FromDate }).IsUnique();
            });
        }

        /// <summary>The columns every reference record has (contract M2 §1.1).</summary>
        private static void ConfigureReference<T>(EntityTypeBuilder<T> entity) where T : ReferenceEntity
        {
            entity.Property(e => e.NameAr).HasMaxLength(ILocalizedName.MaxLength);
            entity.Property(e => e.NameEn).HasMaxLength(ILocalizedName.MaxLength);
            entity.Property(e => e.IsActive).HasDefaultValue(true);
        }

        private static void ConfigureAuditEntries(ModelBuilder builder)
        {
            builder.Entity<AuditEntry>(entry =>
            {
                entry.ToTable(table => table.HasTrigger(AuditEntry.AppendOnlyTrigger));

                entry.Property(a => a.UserName).HasMaxLength(AuditEntry.UserNameMaxLength);
                entry.Property(a => a.Area).HasMaxLength(AuditEntry.AreaMaxLength);
                entry.Property(a => a.EventKey).HasMaxLength(AuditEntry.EventKeyMaxLength);
                entry.Property(a => a.EntityType).HasMaxLength(AuditEntry.EntityTypeMaxLength);
                entry.Property(a => a.EntityId).HasMaxLength(AuditEntry.EntityIdMaxLength);
                entry.Property(a => a.Reference).HasMaxLength(AuditEntry.ReferenceMaxLength);
                entry.Property(a => a.Note).HasMaxLength(AuditEntry.NoteMaxLength);
                entry.Property(a => a.IpAddress).HasMaxLength(AuditEntry.IpAddressMaxLength);
                entry.Property(a => a.TraceId).HasMaxLength(AuditEntry.TraceIdMaxLength);

                entry.HasOne<ApplicationUser>()
                    .WithMany()
                    .HasForeignKey(a => a.UserId)
                    .OnDelete(DeleteBehavior.NoAction);

                entry.HasIndex(a => a.OccurredAt);
                entry.HasIndex(a => new { a.UserId, a.OccurredAt });
                entry.HasIndex(a => new { a.Area, a.OccurredAt });
                entry.HasIndex(a => new { a.EntityType, a.EntityId });
                entry.HasIndex(a => a.Reference);
            });
        }

        /// <summary>
        /// Stops the database from cascading deletes (D21): EF only deletes the dependents it has loaded.
        /// No exception since M1-S3 (users are never hard-deleted; the catalog has none, D71).
        /// </summary>
        private static void DisableDatabaseCascades(ModelBuilder builder)
        {
            var cascades = builder.Model.GetEntityTypes()
                .SelectMany(entity => entity.GetDeclaredForeignKeys())
                .Where(foreignKey => foreignKey.DeleteBehavior == DeleteBehavior.Cascade)
                .ToList();

            foreach (var foreignKey in cascades)
                foreignKey.DeleteBehavior = DeleteBehavior.ClientCascade;
        }

       

    }
         
}

