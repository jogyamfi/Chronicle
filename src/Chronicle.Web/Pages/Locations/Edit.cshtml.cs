using System.ComponentModel.DataAnnotations;
using Chronicle.Web.Data;
using Chronicle.Web.Models;
using Chronicle.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Chronicle.Web.Pages.Locations;

public class EditModel : PageModel
{
    private readonly AppDbContext _db;
    private readonly ICoverImageService _images;

    public EditModel(AppDbContext db, ICoverImageService images)
    {
        _db = db;
        _images = images;
    }

    public int LocationId { get; private set; }
    public int BookId { get; private set; }
    public string BookTitle { get; private set; } = string.Empty;
    public string? ImagePath { get; private set; }

    [BindProperty]
    public LocationInput Input { get; set; } = new();

    [BindProperty]
    public IFormFile? Image { get; set; }

    [BindProperty]
    public bool RemoveImage { get; set; }

    public IReadOnlyList<SceneAppearance> Appearances { get; private set; } = Array.Empty<SceneAppearance>();

    public async Task<IActionResult> OnGetAsync(int id)
    {
        var location = await _db.Locations.Include(l => l.Book).FirstOrDefaultAsync(l => l.Id == id);
        if (location is null)
        {
            return NotFound();
        }

        SetHeader(location);
        Input = new LocationInput
        {
            Name = location.Name,
            Description = location.Description,
        };

        await LoadAppearancesAsync();
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(int id)
    {
        var location = await _db.Locations.Include(l => l.Book).FirstOrDefaultAsync(l => l.Id == id);
        if (location is null)
        {
            return NotFound();
        }

        SetHeader(location);

        if (!ModelState.IsValid)
        {
            await LoadAppearancesAsync();
            return Page();
        }

        location.Name = Input.Name.Trim();
        location.Description = Input.Description;

        if (Image is { Length: > 0 })
        {
            try
            {
                var newPath = await _images.SaveAsync(Image);
                _images.Delete(location.ImagePath);
                location.ImagePath = newPath;
            }
            catch (InvalidOperationException ex)
            {
                ModelState.AddModelError(nameof(Image), ex.Message);
                await LoadAppearancesAsync();
                return Page();
            }
        }
        else if (RemoveImage)
        {
            _images.Delete(location.ImagePath);
            location.ImagePath = null;
        }

        await _db.SaveChangesAsync();

        TempData["Flash"] = "Location saved.";
        return RedirectToPage(new { id });
    }

    public async Task<IActionResult> OnPostDeleteAsync(int id)
    {
        var location = await _db.Locations.FirstOrDefaultAsync(l => l.Id == id);
        if (location is null)
        {
            return NotFound();
        }

        _images.Delete(location.ImagePath);
        _db.Locations.Remove(location);
        await _db.SaveChangesAsync();

        TempData["Flash"] = $"Deleted \u201c{location.Name}\u201d.";
        return RedirectToPage("Index");
    }

    private void SetHeader(Location location)
    {
        LocationId = location.Id;
        BookId = location.BookId;
        BookTitle = location.Book.Title;
        ImagePath = location.ImagePath;
    }

    private async Task LoadAppearancesAsync()
    {
        var linkedIds = await _db.SceneLocations
            .Where(sl => sl.LocationId == LocationId)
            .Select(sl => sl.SceneId)
            .ToListAsync();
        var linkedSet = linkedIds.ToHashSet();

        var ordered = await StoryOrder.ForBookAsync(_db, BookId);
        Appearances = ordered
            .Where(s => linkedSet.Contains(s.SceneId))
            .Select(s => new SceneAppearance(s.SceneId, s.SceneTitle, s.ChapterTitle))
            .ToList();
    }

    public record SceneAppearance(int SceneId, string SceneTitle, string ChapterTitle);

    public class LocationInput
    {
        [Required]
        [StringLength(200)]
        public string Name { get; set; } = string.Empty;

        public string? Description { get; set; }
    }
}
