using Chronicle.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace Chronicle.Web.ViewComponents;

public class BinderViewComponent : ViewComponent
{
    private readonly IBinderService _binder;

    public BinderViewComponent(IBinderService binder)
    {
        _binder = binder;
    }

    public async Task<IViewComponentResult> InvokeAsync()
    {
        int? cookieBookId = int.TryParse(Request.Cookies["CurrentBookId"], out var id) ? id : null;
        var tree = await _binder.BuildTreeForCurrentAsync(cookieBookId);
        return View(tree);
    }
}
