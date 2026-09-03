using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Chronicle.Web.Pages;

[AllowAnonymous]
[ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
[IgnoreAntiforgeryToken]
public class ErrorModel : PageModel
{
    public string? RequestId { get; set; }

    public bool ShowRequestId => !string.IsNullOrEmpty(RequestId);

    public int? StatusCodeValue { get; set; }
    public string Title { get; set; } = "Something went wrong";
    public string Message { get; set; } = "An unexpected error occurred while processing your request.";

    private readonly ILogger<ErrorModel> _logger;

    public ErrorModel(ILogger<ErrorModel> logger)
    {
        _logger = logger;
    }

    public void OnGet(int? statusCode = null)
    {
        RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier;
        StatusCodeValue = statusCode;

        switch (statusCode)
        {
            case 404:
                Title = "Page not found";
                Message = "The page you were looking for doesn't exist or may have been moved.";
                break;
            case 403:
                Title = "Access denied";
                Message = "You don't have permission to view this resource.";
                break;
            case >= 400 and < 500:
                Title = "Request problem";
                Message = "There was a problem with your request. Please check and try again.";
                break;
            case >= 500:
                Title = "Server error";
                Message = "The server ran into a problem completing your request. Please try again.";
                break;
        }
    }
}

