using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class M2RegionPermissions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // M2-S2 (contract M2 §1.8, D97): the Governorates and Cities screens become one,
            // Admin.Regions. Data only, and nothing on a new database: the seed fills the catalog
            // after the migrations. One batch, because the table variable must live across the steps.
            migrationBuilder.Sql("""
                DECLARE @regions int = (SELECT [Id] FROM [PermissionScreens] WHERE [Code] = N'GeneralSettings.Governorates');
                DECLARE @cities int = (SELECT [Id] FROM [PermissionScreens] WHERE [Code] = N'GeneralSettings.Cities');
                DECLARE @admin int = (SELECT [Id] FROM [Modules] WHERE [Code] = N'Admin');

                IF @regions IS NOT NULL AND @admin IS NOT NULL
                BEGIN
                    -- Governorates keeps its rows under the new code, so its holders keep them.
                    UPDATE [PermissionScreens] SET [Code] = N'Admin.Regions', [ModuleId] = @admin WHERE [Id] = @regions;
                    UPDATE [Permissions]
                        SET [Code] = REPLACE([Code], N'GeneralSettings.Governorates.', N'Admin.Regions.')
                        WHERE [ScreenId] = @regions;

                    -- Cities.X → Regions.X, matched by action.
                    DECLARE @map TABLE ([CityId] int PRIMARY KEY, [RegionId] int NOT NULL);
                    INSERT INTO @map ([CityId], [RegionId])
                        SELECT c.[Id], r.[Id]
                        FROM [Permissions] c
                        JOIN [Permissions] r ON r.[ScreenId] = @regions AND r.[Action] = c.[Action]
                        WHERE c.[ScreenId] = @cities;

                    INSERT INTO [CategoryPermissions] ([CategoryId], [PermissionId])
                        SELECT cp.[CategoryId], m.[RegionId]
                        FROM [CategoryPermissions] cp
                        JOIN @map m ON m.[CityId] = cp.[PermissionId]
                        WHERE NOT EXISTS (SELECT 1 FROM [CategoryPermissions] x
                                          WHERE x.[CategoryId] = cp.[CategoryId] AND x.[PermissionId] = m.[RegionId]);

                    -- A user granted one and revoked from the other: the revoke (2) wins.
                    UPDATE o SET [Kind] = 2, [ApprovalRequestId] = NULL
                        FROM [UserPermissionOverrides] o
                        JOIN @map m ON m.[RegionId] = o.[PermissionId]
                        JOIN [UserPermissionOverrides] c ON c.[UserId] = o.[UserId] AND c.[PermissionId] = m.[CityId]
                        WHERE c.[Kind] = 2 AND o.[Kind] = 1;
                    INSERT INTO [UserPermissionOverrides] ([UserId], [PermissionId], [Kind], [ApprovalRequestId], [ChangedBy], [ChangedAt])
                        SELECT o.[UserId], m.[RegionId], o.[Kind], o.[ApprovalRequestId], o.[ChangedBy], o.[ChangedAt]
                        FROM [UserPermissionOverrides] o
                        JOIN @map m ON m.[CityId] = o.[PermissionId]
                        WHERE NOT EXISTS (SELECT 1 FROM [UserPermissionOverrides] x
                                          WHERE x.[UserId] = o.[UserId] AND x.[PermissionId] = m.[RegionId]);

                    -- Permission requests point at the new cell, so a pending one can still be approved.
                    UPDATE a SET [Payload] = CONCAT(N'{"permissionId":', m.[RegionId], N'}')
                        FROM [ApprovalRequests] a
                        JOIN @map m ON a.[Payload] = CONCAT(N'{"permissionId":', m.[CityId], N'}')
                        WHERE a.[Type] = 7;

                    DELETE cp FROM [CategoryPermissions] cp JOIN @map m ON m.[CityId] = cp.[PermissionId];
                    DELETE o FROM [UserPermissionOverrides] o JOIN @map m ON m.[CityId] = o.[PermissionId];

                    -- Exceptions the merge made pointless (D91): a grant the category now has, a revoke of what it lacks.
                    DELETE o
                        FROM [UserPermissionOverrides] o
                        JOIN @map m ON m.[RegionId] = o.[PermissionId]
                        JOIN [AspNetUsers] u ON u.[Id] = o.[UserId]
                        LEFT JOIN [CategoryPermissions] cp ON cp.[CategoryId] = u.[PermissionCategoryId] AND cp.[PermissionId] = o.[PermissionId]
                        WHERE (o.[Kind] = 1 AND cp.[PermissionId] IS NOT NULL) OR (o.[Kind] = 2 AND cp.[PermissionId] IS NULL);

                    DELETE FROM [Permissions] WHERE [ScreenId] = @cities;
                    DELETE FROM [PermissionScreens] WHERE [Id] = @cities;
                END
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Not reversible: who held Cities and who held Governorates is merged above (D97).
        }
    }
}
