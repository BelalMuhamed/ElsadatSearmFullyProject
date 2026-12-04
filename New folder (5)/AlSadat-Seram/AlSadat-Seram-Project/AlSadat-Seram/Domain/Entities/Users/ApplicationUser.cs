using Domain.Common;
using Domain.Entities.Transactions;
using Domain.Enums;
using Microsoft.AspNetCore.Identity;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;

namespace Domain.Entities.Users
{
    /// <summary>
    /// The change log keeps only the account columns people act on (contract M1 §3.3), never the
    /// password hash, the security stamp or the tokens. The category change is logged by the service
    /// as one event with the category names (<c>Audit.UserCategoryChanged</c>), so it isn't listed here.
    /// </summary>
    [Audited(AuditAreas.Users, ReferenceProperty = nameof(FullName), Only =
    [
        nameof(Status), nameof(SuspendedReason), nameof(UserName), nameof(PhoneNumber), nameof(Email), nameof(MustChangePassword)
    ])]
    public class ApplicationUser : IdentityUser
    {
        public ApplicationUser()
        {
            Id = Guid.CreateVersion7().ToString();
            SecurityStamp = Guid.CreateVersion7().ToString();
        }
        public string FullName { get; set; }
        public string? Address { get; set; }
        public Gender? Gender { get; set; }
        public string? CreateBy { get; set; }
        public DateTime? CreateAt { get; set; } = DateTime.UtcNow;
        public string? UpdateBy { get; set; }
        public DateTime? UpdateAt { get; set; }
        public bool IsDeleted { get; set; }
        public string? DeleteBy { get; set; }
        public DateTime? DeleteAt { get; set; }
        //----------- ICollection From RefreshTokens  ---------------------------------
        public ICollection<RefreshToken> RefreshTokens { get; set; } = new List<RefreshToken>();
        //----------- Obj From City and ForeignKey CityId ---------------------------------
        [ForeignKey(nameof(City))]
        public int? CityID { get; set; }
        public virtual City? City { get; set; }
        //----------- ICollection From Previews  ---------------------------------
        public virtual ICollection<Previews> MerchantPreviews { get; set; } = [];
        public virtual ICollection<Previews> PlumberPreviews { get; set; } = [];
        public virtual ICollection<Previews> RepresentativePreviews { get; set; } = [];
        //----------- ICollection From PointTransactions  ---------------------------------
        public virtual ICollection<PointTransactions> SenderTransactions { get; set; } = [];
        public virtual ICollection<PointTransactions> ReceverTransactions { get; set; } = [];

        // ----------- ICollection From RepresentativeCashTransactions  ---------------------------------
        public virtual ICollection<RepresentativeCashTransactions> RepresentativeCashTransactions { get; set; } = [];
        public string PreferredLanguage { get; set; } = "ar"; // "ar" | "en" — moves to UserPreferences (M1-S4)

        // ----------- M1 (contract §1.1) ---------------------------------
        /// <summary>Longest suspension reason.</summary>
        public const int SuspendedReasonMaxLength = 500;

        /// <summary>Set once by the service that creates the account; never changes.</summary>
        public UserType UserType { get; set; } = UserType.Employee;

        /// <summary>Until M9/M11 rewrite their deletes, <see cref="IsDeleted"/> also counts as suspended.</summary>
        public UserStatus Status { get; set; } = UserStatus.Active;

        /// <summary>Required while <see cref="Status"/> is <see cref="UserStatus.Suspended"/>; cleared on reactivation.</summary>
        public string? SuspendedReason { get; set; }

        /// <summary>UTC.</summary>
        public DateTime? SuspendedAt { get; set; }

        /// <summary><c>ApplicationUser.Id</c> from the token of whoever suspended the account.</summary>
        public string? SuspendedBy { get; set; }

        /// <summary>Holds every permission (D63). Set only by the seed; no endpoint changes it.</summary>
        public bool IsSuperAdmin { get; set; }

        /// <summary>Every endpoint but changing the password answers 403 while true (D17).</summary>
        public bool MustChangePassword { get; set; }

        /// <summary>Required for anyone who is not <see cref="IsSuperAdmin"/> (checked in the service, not the database).</summary>
        public int? PermissionCategoryId { get; set; }
        public virtual Domain.Entities.Authorization.PermissionCategory? PermissionCategory { get; set; }

        /// <summary>UTC; written on every successful login.</summary>
        public DateTime? LastLoginAt { get; set; }

        /// <summary>Where <see cref="LastLoginAt"/> came from (display only).</summary>
        public LoginClient? LastLoginClient { get; set; }
    }
}

