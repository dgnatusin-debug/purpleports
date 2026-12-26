using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Porty.Pages;

public class BuyModel : PageModel
{
    private readonly Хранилище _х;
    public BuyModel(Хранилище х) => _х = х;

    public Порт? Порт { get; private set; }

    public IActionResult OnGet(string ид)
    {
        Порт = _х.НайтиПорт(ид);
        if (Порт is null || !Порт.Опубликован) return NotFound();
        return Page();
    }

    // Оплата (пока демо-режим: сразу выдаём ключ доступа).
    // Цена порта задана в рублях; можно заплатить в рублях или в долларах —
    // доллары пересчитываются в рубли по курсу из настроек.
    public IActionResult OnPost(string ид, string? валюта)
    {
        var п = _х.НайтиПорт(ид);
        if (п is null || !п.Опубликован) return NotFound();

        var оп = _х.Оплатить(ид, п.Цена, валюта);
        return RedirectToPage("/Download", new { ид = ид, ключ = оп.Ключ });
    }
}
