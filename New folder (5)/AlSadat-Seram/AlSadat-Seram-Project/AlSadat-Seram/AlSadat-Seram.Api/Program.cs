using AlSadat_Seram.Api.Controllers;
using AlSadat_Seram.Api.Hubs;
using Microsoft.AspNetCore.SignalR;
using AlSadat_Seram.Api.Middlewares;
using AlSadat_Seram.Api.Responses;
using Application.Services.contract;
using Application.Services.contract.Authorization;
using Application.Services.contract.AuthService;
using Application.Services.contract.AuditTrail;
using Application.Services.contract.CurrentUserService;
using Application.Services.contract.Approvals;
using Application.Services.contract.Notifications;
using Application.Services.contract.Finance;
using Application.Services.contract.Numbering;
using Application.Services.contract.Printing;
using Application.Services.contract.Export;
using Application.Services.contract.Import;
using Application.Services.contract.Files;
using Application.Services.contract.JwtService;
using Application.Services.contract.LocalizationService;
using Application.Services.contract.Badges;
using Application.Services.contract.Users;
using Domain.Common;
using Domain.Entities.Users;
using Domain.UnitOfWork.Contract;
using Infrastructure.Data;
using Infrastructure.Data.Interceptors;
using Infrastructure.Services.AuditServices;
using Infrastructure.Services;
using Infrastructure.Services.Authorization;
using Infrastructure.Services.AuthServices;
using Infrastructure.Services.CurrentUserServices;
using Infrastructure.Services.JwtServices;
using Infrastructure.Services.LocalizationServices;
using Infrastructure.Services.ApprovalServices;
using Infrastructure.Services.NotificationServices;
using Infrastructure.Services.PrintingServices;
using Infrastructure.Services.ExportServices;
using Infrastructure.Services.ImportServices;
using Infrastructure.Services.FileServices;
using Infrastructure.Printing;
using Infrastructure.Services.FinanceService;
using Infrastructure.Services.NumberingServices;
using Infrastructure.Services.Badges;
using Infrastructure.Services.Users;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Authorization;
using Microsoft.AspNetCore.ResponseCompression;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using QuestPDF.Infrastructure;
using System.Net;
using System.Security.Claims;
using System.Text;
using Application.Services.contract.Settings;
using Infrastructure.Services.Settings;
using Application.Services.contract.Inventory;
using Infrastructure.Services.Inventory;
using System.Text.Encodings.Web;
using System.Threading.RateLimiting;
internal class Program
{
    private static async Task Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);
        var allowedOrigins = builder.Configuration
    .GetSection("Cors:AllowedOrigins")
    .Get<string[]>();

        // Add services to the container.

        builder.Services.AddSingleton(TimeProvider.System);
        builder.Services.AddScoped<AuditFieldsInterceptor>();
        builder.Services.AddScoped<AuditEntriesInterceptor>();
        builder.Services.AddScoped<NotificationPushInterceptor>();
        builder.Services.AddScoped<UserAccessInvalidationInterceptor>();
        builder.Services.AddSingleton<NotificationPushQueue>();
        builder.Services.AddSingleton<PostedJournalGuardInterceptor>();
        builder.Services.AddSingleton<StockMovementGuardInterceptor>();
        builder.Services.AddSingleton<LoyaltyLedgerGuardInterceptor>();
        // Order matters: the posted-entry, stock-movement and points guards reject the save first (D36), then the audit columns
        // are stamped before the change log diffs the entity.
        builder.Services.AddDbContext<AppDbContext>((serviceProvider, options) =>
          options.UseSqlServer(builder.Configuration.GetConnectionString("con"))
                 .AddInterceptors(
                     serviceProvider.GetRequiredService<PostedJournalGuardInterceptor>(),
                     serviceProvider.GetRequiredService<StockMovementGuardInterceptor>(),
                     serviceProvider.GetRequiredService<LoyaltyLedgerGuardInterceptor>(),
                     serviceProvider.GetRequiredService<AuditFieldsInterceptor>(),
                     serviceProvider.GetRequiredService<AuditEntriesInterceptor>(),
                     serviceProvider.GetRequiredService<NotificationPushInterceptor>(),
                     serviceProvider.GetRequiredService<UserAccessInvalidationInterceptor>()));
        builder.Services.AddScoped<IAuditTrail, AuditTrail>();
        builder.Services.AddScoped<IDocumentNumberService, DocumentNumberService>();
        builder.Services.AddScoped<IJournalPostingService, JournalPostingService>();
        builder.Services.AddScoped<IAccountService, AccountService>();
        builder.Services.AddScoped<IJournalEntryService, JournalEntryService>();
        builder.Services.AddScoped<IApprovalService, ApprovalService>();
        builder.Services.AddScoped<INotificationPublisher, NotificationPublisher>();
        builder.Services.AddScoped<INotificationService, NotificationService>();
        builder.Services.AddScoped<ICompanyProfileProvider, CompanyProfileProvider>();
        builder.Services.AddScoped<ICompanyProfileService, CompanyProfileService>();
        builder.Services.AddScoped<IPrintLogService, PrintLogService>();
        builder.Services.AddScoped<IPrintContextFactory, PrintContextFactory>();
        builder.Services.AddScoped<IDocumentPrinter, DocumentPrinter>();
        builder.Services.AddScoped<IExportService, ExportService>();
        builder.Services.AddScoped<IImportService, ImportService>();
        builder.Services.AddScoped<IRegionService, RegionService>();
        builder.Services.AddScoped<RegionImportDefinition>();
        builder.Services.AddScoped<ILeaveTypeService, LeaveTypeService>();
        builder.Services.AddScoped<IHolidayService, HolidayService>();
        builder.Services.AddScoped<IDepartmentService, DepartmentService>();
        builder.Services.AddScoped<IProductCategoryService, ProductCategoryService>();
        builder.Services.AddScoped<IProductService, ProductService>();
        builder.Services.AddScoped<Application.Services.contract.Parties.ICustomerService, Infrastructure.Services.Parties.CustomerService>();
        builder.Services.AddScoped<Application.Services.contract.Parties.IPlumberService, Infrastructure.Services.Parties.PlumberService>();
        builder.Services.AddScoped<Application.Services.contract.Parties.ISupplierService, Infrastructure.Services.Parties.SupplierService>();
        builder.Services.AddScoped<ProductImportDefinition>();
        builder.Services.AddScoped<Application.Services.contract.Parties.IOpeningBalanceService, Infrastructure.Services.Parties.OpeningBalanceService>();
        builder.Services.AddScoped<Infrastructure.Services.Parties.CustomerImportDefinition>();
        builder.Services.AddScoped<Infrastructure.Services.Parties.SupplierImportDefinition>();
        builder.Services.AddScoped<Infrastructure.Services.Parties.PlumberImportDefinition>();
        builder.Services.AddScoped<Application.Services.contract.Purchases.IPurchaseInvoiceService, Infrastructure.Services.Purchases.PurchaseInvoiceService>();
        builder.Services.AddScoped<Application.Services.contract.Purchases.IPurchaseConfirmationService, Infrastructure.Services.Purchases.PurchaseConfirmationService>();
        builder.Services.AddScoped<Application.Services.contract.Purchases.IPurchaseCancellationService, Infrastructure.Services.Purchases.PurchaseCancellationService>();
        builder.Services.AddScoped<Application.Services.contract.Purchases.IPurchaseCancelRequestService, Infrastructure.Services.Purchases.PurchaseCancelRequestService>();
        builder.Services.AddScoped<Application.Services.contract.Purchases.IPurchaseInvoiceDetailsService, Infrastructure.Services.Purchases.PurchaseInvoiceDetailsService>();
        builder.Services.AddScoped<Application.Services.contract.Purchases.IPurchaseReturnService, Infrastructure.Services.Purchases.PurchaseReturnService>();
        builder.Services.AddScoped<Application.Services.contract.Purchases.IPurchaseReturnReadService, Infrastructure.Services.Purchases.PurchaseReturnReadService>();
        builder.Services.AddScoped<Application.Services.contract.Purchases.IPurchaseReturnCancellationService, Infrastructure.Services.Purchases.PurchaseReturnCancellationService>();
        builder.Services.AddScoped<Application.Services.contract.Purchases.IPurchaseReturnCancelRequestService, Infrastructure.Services.Purchases.PurchaseReturnCancelRequestService>();
        builder.Services.AddScoped<Application.Services.contract.Purchases.IPurchasePrintService, Infrastructure.Services.Purchases.PurchasePrintService>();
        builder.Services.AddScoped<Application.Services.contract.Purchases.ISupplierPurchasesService, Infrastructure.Services.Purchases.SupplierPurchasesService>();
        builder.Services.AddScoped<IWarehouseService, WarehouseService>();
        builder.Services.AddScoped<IStockLedger, StockLedger>();
        builder.Services.AddScoped<Application.Services.contract.Loyalty.ILoyaltyLedger, Infrastructure.Services.Loyalty.LoyaltyLedger>();
        builder.Services.AddScoped<Application.Services.contract.Loyalty.ILoyaltyPointsService, Infrastructure.Services.Loyalty.LoyaltyPointsService>();
        builder.Services.AddScoped<IOpeningStockService, OpeningStockService>();
        builder.Services.AddScoped<IStockTransferService, StockTransferService>();
        builder.Services.AddScoped<IStockTransferRequestService, StockTransferRequestService>();
        builder.Services.AddScoped<IStockMatrixService, StockMatrixService>();
        builder.Services.AddScoped<IStockCountService, StockCountService>();
        builder.Services.AddScoped<IStockCountFileService, StockCountFileService>();
        builder.Services.AddScoped<IStockCardService, StockCardService>();
        builder.Services.AddScoped<IInventoryLookupService, InventoryLookupService>();
        builder.Services.AddScoped<ILookupService, LookupService>();
        builder.Services.AddScoped<IChangeLogService, ChangeLogService>();
        builder.Services.Configure<FileStorageOptions>(builder.Configuration.GetSection(FileStorageOptions.SectionName));
        builder.Services.AddSingleton<IFileStorage, LocalFileStorage>();
        builder.Services.AddScoped<IAttachmentService, AttachmentService>();


        builder.Services.AddCors(options =>
        {
            options.AddPolicy("AllowFrontend", policy =>
            {
                // Credentials for the web's refresh cookie (D50 b), so only the configured origins.
                // The mobile apps send no Origin header: CORS doesn't apply to them.
                policy
                    .WithOrigins(allowedOrigins ?? [])
                    .AllowAnyMethod()
                    .AllowAnyHeader()
                    .AllowCredentials();
            });
        });
        #region Role-Based Authorization Policies

        // new
        #region Role-Based + Permission-Based Authorization Policies

        builder.Services.AddAuthorization(options =>
        {
            // Static/fixed catalog (Decision 5) — one named policy per EmployeePermissions
            // constant, registered explicitly rather than via a dynamic policy provider.
            var permissionCatalog = new Domain.Common.PermissionCatalog();
            foreach (var permission in permissionCatalog.AllPermissions)
            {
                options.AddPolicy(permission.Code, policy =>
                    policy.Requirements.Add(new Infrastructure.Authorization.PermissionRequirement(permission.Code)));
            }
            options.AddPolicy(Domain.Common.PermissionPolicies.CatalogRead, policy =>
                policy.Requirements.Add(new Infrastructure.Authorization.PermissionRequirement(Domain.Common.PermissionPolicies.CatalogReadCodes)));
            options.AddPolicy(Domain.Common.PermissionPolicies.CategoryListRead, policy =>
                policy.Requirements.Add(new Infrastructure.Authorization.PermissionRequirement(Domain.Common.PermissionPolicies.CategoryListReadCodes)));
            options.AddPolicy(Domain.Common.PermissionPolicies.ProductCategoryListRead, policy =>
                policy.Requirements.Add(new Infrastructure.Authorization.PermissionRequirement(Domain.Common.PermissionPolicies.ProductCategoryListReadCodes)));
            options.AddPolicy(Domain.Common.PermissionPolicies.CustomerWrite, policy =>
                policy.Requirements.Add(new Infrastructure.Authorization.PermissionRequirement(Domain.Common.PermissionPolicies.CustomerWriteCodes)));
            options.AddPolicy(Domain.Common.PermissionPolicies.SupplierWrite, policy =>
                policy.Requirements.Add(new Infrastructure.Authorization.PermissionRequirement(Domain.Common.PermissionPolicies.SupplierWriteCodes)));
            options.AddPolicy(Domain.Common.PermissionPolicies.PlumberWrite, policy =>
                policy.Requirements.Add(new Infrastructure.Authorization.PermissionRequirement(Domain.Common.PermissionPolicies.PlumberWriteCodes)));
            options.AddPolicy(Domain.Common.PermissionPolicies.PurchaseInvoiceWrite, policy =>
                policy.Requirements.Add(new Infrastructure.Authorization.PermissionRequirement(Domain.Common.PermissionPolicies.PurchaseInvoiceWriteCodes)));
            options.AddPolicy(Domain.Common.PermissionPolicies.PurchaseReturnWrite, policy =>
                policy.Requirements.Add(new Infrastructure.Authorization.PermissionRequirement(Domain.Common.PermissionPolicies.PurchaseReturnWriteCodes)));
            options.AddPolicy(Domain.Common.PermissionPolicies.PurchasePrices, policy =>
                policy.Requirements.Add(new Infrastructure.Authorization.PermissionRequirement(Domain.Common.PermissionPolicies.PurchasePricesCodes)));
            options.AddPolicy(Domain.Common.PermissionPolicies.SupplierLookup, policy =>
                policy.Requirements.Add(new Infrastructure.Authorization.PermissionRequirement(Domain.Common.PermissionPolicies.SupplierLookupCodes)));
        });
        builder.Services.AddSingleton<IAuthorizationHandler, Infrastructure.Authorization.PermissionAuthorizationHandler>();
        builder.Services.AddSingleton<IAuthorizationHandler, Infrastructure.Authorization.SuperAdminRolesHandler>();
        builder.Services.AddSingleton<Domain.Common.IPermissionCatalog, Domain.Common.PermissionCatalog>();

        builder.Host.UseDefaultServiceProvider(o =>
        {
            o.ValidateOnBuild = true;
            o.ValidateScopes = true;
        });

        builder.Services.AddControllers(options =>
        {
            options.Filters.Add(new AuthorizeFilter(
                new AuthorizationPolicyBuilder()
                    .RequireAuthenticatedUser()
                    .Build()));
            // C2: a user who must change the initial password can only change it or log out.
            options.Filters.Add<AlSadat_Seram.Api.Filters.PasswordChangeRequiredFilter>();
        })
        .AddControllersAsServices()
        // Same encoder MVC uses by default, so Arabic is not escaped in errors written outside MVC either.
        .AddJsonOptions(options =>
            options.JsonSerializerOptions.Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping)
        .ConfigureApiBehaviorOptions(options =>
        {
            // Bare status results (415, NotFound()...) stay empty here and get the standard
            // envelope from the status code pages below.
            options.SuppressMapClientErrors = true;
            options.InvalidModelStateResponseFactory = context =>
            {
                var errorWriter = context.HttpContext.RequestServices.GetRequiredService<ApiErrorWriter>();
                return new BadRequestObjectResult(
                    errorWriter.CreateValidation(context.HttpContext, context.ModelState));
            };
        });
        #endregion
        #endregion

        #region Global CORS Policy
        // Users only — no roles (D63, D69). The JWT bearer scheme is the default; Identity's
        // SignInManager is kept for CheckPasswordSignInAsync (lockout).
        builder.Services.AddIdentityCore<ApplicationUser>(options =>
        {

            options.Password.RequireDigit = true;
            options.Password.RequireLowercase = true;
            options.Password.RequireUppercase = false;
            options.Password.RequireNonAlphanumeric = false;
            options.Password.RequiredLength = 6;
            // Unique when set, and required only for staff: OptionalEmailUserValidator (contract M5 §1.2).
            options.User.RequireUniqueEmail = false;
            options.Lockout.MaxFailedAccessAttempts = 5;
            options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
            options.Lockout.AllowedForNewUsers = true;

        })
        .AddSignInManager()
        .AddUserValidator<Infrastructure.Services.AuthServices.OptionalEmailUserValidator>()
        .AddEntityFrameworkStores<AppDbContext>()
        .AddDefaultTokenProviders();

        builder.Services.AddResponseCompression(options =>
        {
            options.EnableForHttps = true;
            options.Providers.Add<BrotliCompressionProvider>();
            options.Providers.Add<GzipCompressionProvider>();
        });
        #endregion

        #region Swagger with JWT Authentication
        builder.Services.AddSwaggerGen(c =>
        {
            c.SwaggerDoc("v1",new OpenApiInfo { Title = "AlSadat Seram Project API",Version = "v1" });

            c.AddSecurityDefinition("Bearer",new OpenApiSecurityScheme
            {
                Description = "JWT Authorization header using the Bearer scheme. Example: \"Bearer {token}\"",
                Name = "Authorization",
                In = ParameterLocation.Header,
                Type = SecuritySchemeType.ApiKey,
                Scheme = "Bearer"
            });

            c.AddSecurityRequirement(new OpenApiSecurityRequirement
            {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            new string[] {}
        }
            });

        });
        var jwtSettings = builder.Configuration.GetSection("JwtSettings");
        builder.Services.Configure<JwtSettings>(jwtSettings);

        builder.Services.AddAuthentication(options =>
        {
            options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
            options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
        }).AddJwtBearer(options =>
        {
            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidateAudience = true,
                ValidateLifetime = true,
                ValidateIssuerSigningKey = true,

                ValidIssuer = jwtSettings["Issuer"],
                ValidAudience = jwtSettings["Audience"],
                IssuerSigningKey = new SymmetricSecurityKey(
                    Encoding.UTF8.GetBytes(jwtSettings["Key"])),
                ClockSkew = TimeSpan.FromSeconds(30)
            };
            // Every token is checked against the user's current stamp and status (D3, D76); the
            // hub's access_token query is read there too.
            options.EventsType = typeof(AlSadat_Seram.Api.Authentication.SessionJwtBearerEvents);
        });
        builder.Services.AddScoped<AlSadat_Seram.Api.Authentication.SessionJwtBearerEvents>();
        builder.Services.Configure<AuthSessionOptions>(builder.Configuration.GetSection("Auth"));
        #endregion
        QuestPDF.Settings.License = LicenseType.Community;
        builder.Services.AddEndpointsApiExplorer();

        builder.Services.AddHttpContextAccessor();
        builder.Services.AddMemoryCache();
        // D3/D68: a user's access is read per request through HybridCache — memory, plus Redis as L2
        // when ConnectionStrings:redis is set (Azure); without it, memory only.
        var redisConnection = builder.Configuration.GetConnectionString("redis");
        if (!string.IsNullOrWhiteSpace(redisConnection))
            builder.Services.AddStackExchangeRedisCache(options => options.Configuration = redisConnection);
        builder.Services.AddHybridCache();
        builder.Services.AddScoped<IUserAccessService, UserAccessService>();
        builder.Services.AddSignalR();
        builder.Services.AddSingleton<IUserIdProvider, TokenUserIdProvider>();
        builder.Services.AddSingleton<INotificationPushSender, SignalRNotificationPushSender>();
        builder.Services.AddHostedService<NotificationPushWorker>();
        builder.Services.AddScoped(typeof(IUnitOfWork),typeof(Infrastructure.UnitOfWork.UnitOfWork));

        builder.Services.AddScoped(typeof(IServiceManager),typeof(ServiceManager));
        builder.Services.AddScoped<ICurrentUserService, CurrentUserService>();
        builder.Services.AddScoped<IJwtService, JwtService>();
        builder.Services.AddScoped<IUserPermissionService, UserPermissionService>();
        builder.Services.AddScoped<IUserAdminService, UserAdminService>();
        builder.Services.AddScoped<IPermissionCatalogService, PermissionCatalogService>();
        builder.Services.AddScoped<IPermissionCategoryService, PermissionCategoryService>();
        builder.Services.AddScoped<IPermissionRequestService, PermissionRequestService>();
        builder.Services.AddScoped<IApprovalHandler, PermissionRequestHandler>();
        builder.Services.AddScoped<IApprovalHandler, PasswordResetHandler>();
        builder.Services.AddScoped<IApprovalHandler, StockTransferRequestHandler>();
        builder.Services.AddScoped<IApprovalHandler, Infrastructure.Services.Purchases.PurchaseCancelRequestHandler>();
        builder.Services.AddScoped<IApprovalHandler, Infrastructure.Services.Purchases.PurchaseReturnCancelRequestHandler>();
        builder.Services.AddScoped<IPasswordResetService, PasswordResetService>();
        builder.Services.AddScoped<IMeService, MeService>();
        builder.Services.AddScoped<IBadgeService, BadgeService>();
        builder.Services.AddScoped<IAuthenticationService, AuthenticationService>();
        builder.Services.AddHttpContextAccessor();
        builder.Services.AddScoped<ILocalizationService, LocalizationService>();
        builder.Services.AddScoped<ApiErrorWriter>();
        #region Global Rate Limiting
        builder.Services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.OnRejected = (context, _) =>
            {
                if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
                    context.HttpContext.Response.Headers.RetryAfter = ((int)retryAfter.TotalSeconds).ToString();
                return ValueTask.CompletedTask;
            };
            options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext,string>(httpContext =>
                RateLimitPartition.GetFixedWindowLimiter(
                    partitionKey: Infrastructure.Authorization.RateLimitKey.For(httpContext),
                    factory: partition => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = 100,
                        Window = TimeSpan.FromMinutes(1)
                    }));

            // «نسيت كلمة السر» (contract M1 §2.1): 5 requests per 15 minutes per IP, on top of the global limit.
            options.AddPolicy(AuthController.ForgotPasswordRateLimit, httpContext =>
                RateLimitPartition.GetFixedWindowLimiter(
                    partitionKey: Infrastructure.Authorization.RateLimitKey.ForIp(httpContext),
                    factory: _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = 5,
                        Window = TimeSpan.FromMinutes(15)
                    }));
        });
        #endregion

        var app = builder.Build();
        await app.MigrateAndSeedDatabaseAsync();
        app.Use(async (context, next) =>
        {
            if (context.Request.Path.StartsWithSegments("/api"))
            {
                var logger = context.RequestServices.GetRequiredService<ILogger<Program>>();

                logger.LogInformation("🌐 API Request: {Method} {Path}",
                    context.Request.Method, context.Request.Path);

                var hasAuthHeader = context.Request.Headers.ContainsKey("Authorization");
                logger.LogInformation("🔑 Auth header present: {HasAuthHeader}", hasAuthHeader);

                await next();

                logger.LogInformation("📤 API Response: {StatusCode} for {Path}",
                    context.Response.StatusCode, context.Request.Path);
            }
            else
            {
                await next();
            }
        });



        // Configure the HTTP request pipeline.
        if (app.Environment.IsDevelopment())
        {
            app.UseSwagger();
            app.UseSwaggerUI();
        }
        #region Global Exception Handling Middleware
        app.UseMiddleware<ExceptionHandlingMiddleware>();
        // Gives the standard envelope to every empty error response (401, 403, 404, 405, 415, 429).
        app.UseStatusCodePages(context =>
        {
            var httpContext = context.HttpContext;
            var errorWriter = httpContext.RequestServices.GetRequiredService<ApiErrorWriter>();
            return errorWriter.WriteAsync(httpContext, (HttpStatusCode)httpContext.Response.StatusCode);
        });
        //app.UseHttpsRedirection();
        app.UseResponseCompression(); 
        app.UseStaticFiles();
        app.UseRouting();

        app.UseCors("AllowFrontend");

        app.UseAuthentication();
        app.UseAuthorization();

        app.UseRateLimiter();

        app.MapControllers();
        app.MapHub<NotificationsHub>(NotificationsHub.Path);
        // An unknown /api route must stay a JSON 404/405, not the single-page app.
        app.MapFallbackToFile("/", "index.html");
        app.MapFallbackToFile("{*path:nonfile:regex(^(?!api(/|$)).*$)}", "index.html");

        #endregion

        app.Run();
    }
}