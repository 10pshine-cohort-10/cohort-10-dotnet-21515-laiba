using System.ComponentModel.DataAnnotations;

namespace TaskManagement.Infrastructure.Storage;

public sealed class LocalFileStorageOptions
{
    public const string SectionName = "FileStorage";

    /// <summary>
    /// The folder uploaded files are kept in. The API resolves a relative path against its content root.
    /// </summary>
    [Required]
    public string RootPath { get; set; } = string.Empty;
}
