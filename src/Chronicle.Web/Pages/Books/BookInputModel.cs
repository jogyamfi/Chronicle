using System.ComponentModel.DataAnnotations;

namespace Chronicle.Web.Pages.Books;

public class BookInputModel
{
    [Required]
    [StringLength(300)]
    public string Title { get; set; } = string.Empty;

    [StringLength(300)]
    public string? Subtitle { get; set; }

    public string? Description { get; set; }

    [StringLength(100)]
    public string? Genre { get; set; }

    [Range(1, 100_000_000, ErrorMessage = "Word-count target must be a positive number.")]
    public int? WordCountTarget { get; set; }
}
