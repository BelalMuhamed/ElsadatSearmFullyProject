namespace Application.DTOs.Inventory;

/// <summary>A product category on the «التصنيفات» tab of screen 31 (contract M4 §2.2).</summary>
/// <param name="Id">The category.</param>
/// <param name="Name">Its name in the request's language.</param>
/// <param name="NameAr">Arabic name, for the inline edit.</param>
/// <param name="NameEn">English name, for the inline edit.</param>
/// <param name="IsActive">False = not offered for new products.</param>
/// <param name="ProductCount">Products in it, active or not; delete is refused while above zero.</param>
public sealed record ProductCategoryDto(int Id, string Name, string NameAr, string? NameEn, bool IsActive, int ProductCount);
