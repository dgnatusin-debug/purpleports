using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Porty.Pages;

public class IndexModel : PageModel
{
    private readonly Хранилище _х;
    public IndexModel(Хранилище х) => _х = х;

    [BindProperty(SupportsGet = true)] public string? Поиск { get; set; }
    [BindProperty(SupportsGet = true)] public string? Тег { get; set; }
    [BindProperty(SupportsGet = true)] public string? Сортировка { get; set; }

    public List<Порт> Порты { get; private set; } = new();
    public List<string> Теги { get; private set; } = new();

    public void OnGet()
    {
        Порты = _х.Видимые(Поиск, Тег, Сортировка);
        Теги = _х.ВсеТеги();
    }
}
