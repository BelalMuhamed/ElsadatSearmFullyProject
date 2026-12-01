namespace Application.Services.contract.Files;

/// <summary>
/// Where file bytes are kept (F11, D8): a local folder now, Azure Blob Storage at deploy. Callers use
/// <c>IAttachmentService</c>; only it talks to the storage. Keys are made by the system, never by users.
/// </summary>
public interface IFileStorage
{
    /// <summary>Stores <paramref name="content"/> under <paramref name="key"/>, replacing nothing (a key is used once).</summary>
    /// <param name="key">A system-made key, e.g. <c>2026/12/3f2a….png</c>.</param>
    /// <param name="content">The bytes, read from the current position.</param>
    /// <param name="cancellationToken">Cancels the write.</param>
    Task SaveAsync(string key, Stream content, CancellationToken cancellationToken = default);

    /// <summary>Opens the file for reading, or returns null when it is not there.</summary>
    /// <param name="key">The key given to <see cref="SaveAsync"/>.</param>
    /// <param name="cancellationToken">Cancels the open.</param>
    Task<Stream?> OpenReadAsync(string key, CancellationToken cancellationToken = default);

    /// <summary>Deletes the file; does nothing when it is not there.</summary>
    /// <param name="key">The key given to <see cref="SaveAsync"/>.</param>
    /// <param name="cancellationToken">Cancels the delete.</param>
    Task DeleteAsync(string key, CancellationToken cancellationToken = default);
}
