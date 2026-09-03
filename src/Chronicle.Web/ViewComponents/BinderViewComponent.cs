using Chronicle.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace Chronicle.Web.ViewComponents;

public class BinderViewComponent : ViewComponent
{
    private readonly IBinderService _binder;
    private readonly ICurrentBookAccessor _currentBook;

    public BinderViewComponent(IBinderService binder, ICurrentBookAccessor currentBook)
    {
        _binder = binder;
        _currentBook = currentBook;
    }

    public async Task<IViewComponentResult> InvokeAsync()
    {
        var bookId = await _currentBook.GetIdAsync();
        var tree = bookId is int id ? await _binder.BuildTreeAsync(id) : null;
        return View(tree);
    }
}
