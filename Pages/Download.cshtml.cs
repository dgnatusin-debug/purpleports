using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Porty.Pages;

public class DownloadModel : PageModel
{
    private readonly Хранилище _х;
    public DownloadModel(Хранилище х) => _х = х;

    public Порт? Порт { get; private set; }
    public string Ключ { get; private set; } = "";

    public IActionResult OnGet(string ид, string? ключ)
    {
        Порт = _х.НайтиПорт(ид);
        if (Порт is null || !Порт.Опубликован) return NotFound();
        if (!_х.ДоступОплачен(ид, ключ)) return RedirectToPage("/Buy", new { ид });

        Ключ = ключ!;
        return Page();
    }
}
