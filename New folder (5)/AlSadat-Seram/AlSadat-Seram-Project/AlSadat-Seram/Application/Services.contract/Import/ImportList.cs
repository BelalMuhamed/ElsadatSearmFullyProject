namespace Application.Services.contract.Import;

/// <summary>One name a template offers.</summary>
/// <param name="Name">The name, in the request's language.</param>
/// <param name="Group">The name it belongs to in <see cref="ImportList.GroupColumn"/>, e.g. a city's governorate.</param>
public sealed record ImportListItem(string Name, string? Group = null);

/// <summary>
/// The names a column of the template offers from the database, unlike <see cref="ImportField.OptionKeys"/>
/// they are only a help: the engine doesn't refuse another name, the module's own check does.
/// </summary>
/// <param name="Column">The column's key.</param>
/// <param name="Items">The names; the ones of a group follow each other.</param>
/// <param name="GroupColumn">
/// The key of the column whose cell narrows this one's list to its group; null when the list never changes.
/// </param>
public sealed record ImportList(string Column, IReadOnlyList<ImportListItem> Items, string? GroupColumn = null);
