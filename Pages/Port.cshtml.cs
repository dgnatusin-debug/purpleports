using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Porty.Pages;

public class PortModel : PageModel
{
    private readonly Хранилище _х;
    public PortModel(Хранилище х) => _х = х;

    public Порт? Порт { get; private set; }

    public IActionResult OnGet(string ид)
    {
        Порт = _х.НайтиПорт(ид);
        if (Порт is null || !Порт.Опубликован) return NotFound();
        return Page();
    }
}
