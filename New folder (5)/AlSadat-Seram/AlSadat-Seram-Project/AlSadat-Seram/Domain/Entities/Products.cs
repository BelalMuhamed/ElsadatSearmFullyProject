using Domain.Common;
using Domain.Entities.Commonitems;
using Domain.Entities.Invoices;
using System.ComponentModel.DataAnnotations.Schema;

namespace Domain.Entities
{
    /// <summary>
    /// A product (contract M4 §1.3). The code can't change after the product's first movement; an inactive
    /// product isn't offered in new documents but its stock still moves by returns and counts. Its image is
    /// an <c>Attachment</c> owned by <see cref="AttachmentOwner"/>.
    /// </summary>
    [Audited(AuditAreas.Products, ReferenceProperty = nameof(NameAr))]
    public class Products : ReferenceEntity
    {
        /// <summary><c>Attachments.OwnerType</c> of a product's image.</summary>
        public const string AttachmentOwner = "Product";

        /// <summary>Largest product image: 2 MB (contract M4 §1.3).</summary>
        public const long MaxImageBytes = 2 * 1024 * 1024;

        /// <summary>Longest product code.</summary>
        public const int CodeMaxLength = 50;

        /// <summary>Unique code printed on invoices and slips: upper-case letters, digits and «-».</summary>
        public string Code { get; set; } = string.Empty;

        /// <summary>The product's category.</summary>
        public int CategoryId { get; set; }
        public ProductCategory Category { get; set; } = null!;

        [Column(TypeName = "money")]
        public decimal SellingPrice { get; set; }

        /// <summary>Loyalty points a plumber earns per unit.</summary>
        public int PointsPerUnit { get; set; }

        /// <summary>The minimum per warehouse that stocks the product; 0 = no minimum.</summary>
        [Column(TypeName = "decimal(18,3)")]
        public decimal MinStockPerWarehouse { get; set; }

        public virtual ICollection<PurchaseInvoiceItems> PurchaseInvoiceItems { get; set; } = [];
        public virtual ICollection<SalesInvoiceItems> SalesInvoiceItems { get; set; } = [];
    }
}
