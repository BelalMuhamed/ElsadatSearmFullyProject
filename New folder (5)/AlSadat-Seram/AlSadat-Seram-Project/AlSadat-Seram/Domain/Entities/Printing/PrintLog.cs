using Domain.Enums;

namespace Domain.Entities.Printing;

/// <summary>
/// One print of one document (F12): feeds «آخر طباعة» on the document and remembers the last paper
/// size each user chose per form. Written only by <c>IPrintLogService</c>; never changed.
/// </summary>
public class PrintLog
{
    public const int UserNameMaxLength = 200;

    public long Id { get; set; }

    /// <summary>Which printed form.</summary>
    public PrintTemplate Template { get; set; }

    /// <summary>The kind of document printed.</summary>
    public DocumentType DocumentType { get; set; }

    /// <summary>The document's id in its own table.</summary>
    public int DocumentId { get; set; }

    /// <summary>The paper it was printed on.</summary>
    public PaperSize PaperSize { get; set; }

    /// <summary><c>ApplicationUser.Id</c> of who printed it, from the token.</summary>
    public string PrintedBy { get; set; } = string.Empty;

    /// <summary>The printer's full name at that time, so the history reads the same after a rename.</summary>
    public string? PrintedByName { get; set; }

    /// <summary>When it was printed (UTC).</summary>
    public DateTime PrintedAt { get; set; }
}
