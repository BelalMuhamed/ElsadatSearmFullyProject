using Domain.Common;
using Domain.Entities.Commonitems;
using Domain.Enums;
using System.ComponentModel.DataAnnotations;

namespace Domain.Entities.Finance
{
    /// <summary>
    /// A journal entry (قيد يومية). System entries are written only by
    /// <c>IJournalPostingService</c> (D35); once posted, the entry and its lines never change —
    /// a mistake is corrected by a reversal entry (D36, D37).
    /// </summary>
    [Audited(AuditAreas.Accounting, ReferenceProperty = nameof(EntryNumber),
        Only = [nameof(Status), nameof(EntryDate), nameof(Desc), nameof(ReferenceNo), nameof(ManualType)])]
    public class JournalEntries : BaseEntity, IAuditedEntity
    {
        public const int EntryNumberMaxLength = 20;
        public const int DescriptionMaxLength = 500;
        public const int ReferenceNoMaxLength = 50;

        /// <summary>The accounting date the user picked (a <c>date</c> column); never in the future.</summary>
        public DateTime EntryDate { get; set; }

        /// <summary>Old services only (D35): new code reads <see cref="SourceType"/>. Goes with the last old service (M9).</summary>
        public ReferenceType? referenceType { get; set; }
        public string Desc { get; set; }
        public string? ReferenceNo { get; set; }

        /// <summary>
        /// Draft or posted. Starts as <see cref="JournalEntryStatus.Posted"/> because the old services
        /// never set it (they relied on the old <c>IsPosted</c> default); new code always sets it.
        /// </summary>
        public JournalEntryStatus Status { get; set; } = JournalEntryStatus.Posted;

        /// <summary>When the entry was posted (UTC); null on a draft.</summary>
        public DateTime? PostedAt { get; set; }

        /// <summary>The id of the user who posted it, from the token; null on a draft or an old-service entry.</summary>
        public string? PostedBy { get; set; }

        /// <summary>The kind of a manual entry; null on a system entry.</summary>
        public ManualJournalType? ManualType { get; set; }

        /// <summary>
        /// <c>JE-0001</c>, from <c>IDocumentNumberService</c>, taken when the entry is posted (D111):
        /// null on a draft, and on entries the old services write until their module moves to the engine (D35).
        /// </summary>
        public string? EntryNumber { get; set; }

        /// <summary>The kind of document the entry comes from; null on old-service entries (D35).</summary>
        public JournalSourceType? SourceType { get; set; }

        /// <summary>The id of that document (invoice, voucher, payroll run…); null for a manual entry.</summary>
        public int? SourceId { get; set; }

        /// <summary>True when the system wrote it: it can't be edited, deleted or reversed by hand.</summary>
        public bool IsSystemGenerated { get; set; }

        /// <summary>The entry this one reverses; an entry is reversed at most once.</summary>
        public int? ReversalOfEntryId { get; set; }

        public virtual JournalEntries? ReversalOf { get; set; }

        public string? CreatedBy { get; set; }
        public DateTime CreatedAt { get; set; }
        public string? UpdatedBy { get; set; }
        public DateTime? UpdatedAt { get; set; }

        /// <summary>Two people editing or posting the same draft at once: the second gets 409 (D33).</summary>
        [Timestamp]
        public byte[] RowVersion { get; set; } = [];

        public virtual List<JournalEntryDetails> Details { get; set; } = new List<JournalEntryDetails>();
    }
}
