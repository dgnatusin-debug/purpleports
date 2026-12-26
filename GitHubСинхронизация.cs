using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace Porty;

/// <summary>
/// Автосохранение данных сайта в GitHub через Contents API.
/// Нужно на бесплатном хостинге, где файлы контейнера сбрасываются при перезапуске (Render free).
/// Включается переменными окружения:
///   GITHUB_TOKEN  — токен GitHub (fine-grained, Contents: Read and write)  [обязательно]
///   GITHUB_REPO   — «владелец/репозиторий» (по умолчанию dgnatusin-debug/purpleports)
///   GITHUB_BRANCH — ветка (по умолчанию main)
/// </summary>
public sealed class GitHubСинхронизация
{
    private readonly HttpClient _http = null!;
    private readonly string _владелец = "";
    private readonly string _репо = "";
    private readonly string _ветка = "main";
    private readonly object _блок = new();

    public bool Включена { get; }
    public string? ПоследняяОшибка { get; private set; }
    public string? ПоследнееСохранение { get; private set; }

    public GitHubСинхронизация()
    {
        var токен = (Environment.GetEnvironmentVariable("GITHUB_TOKEN") ?? "").Trim();
        var репо = (Environment.GetEnvironmentVariable("GITHUB_REPO") ?? "dgnatusin-debug/purpleports").Trim();
        _ветка = (Environment.GetEnvironmentVariable("GITHUB_BRANCH") ?? "main").Trim();

        if (токен.Length == 0 || !репо.Contains('/')) { Включена = false; return; }

        var части = репо.Split('/', 2);
        _владелец = части[0].Trim();
        _репо = части[1].Trim();

        _http = new HttpClient { Timeout = TimeSpan.FromSeconds(40) };
        _http.DefaultRequestHeaders.UserAgent.ParseAdd("PurplePorts/1.0");
        _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", токен);
        _http.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
        _http.DefaultRequestHeaders.Add("X-GitHub-Api-Version", "2022-11-28");
        Включена = true;
    }

    private string Адрес(string путьВРепо)
    {
        var сегменты = путьВРепо.Replace('\\', '/')
            .Split('/', StringSplitOptions.RemoveEmptyEntries)
            .Select(Uri.EscapeDataString);
        return $"https://api.github.com/repos/{_владелец}/{_репо}/contents/" + string.Join('/', сегменты);
    }

    /// <summary>Записать (создать или обновить) файл в репозитории. true — если получилось.</summary>
    public bool Отправить(string путьВРепо, byte[] содержимое, string сообщение)
    {
        if (!Включена) return false;
        lock (_блок)
        {
            try
            {
                string? sha = null;
                using (var get = _http.GetAsync(Адрес(путьВРепо) + "?ref=" + Uri.EscapeDataString(_ветка)).GetAwaiter().GetResult())
                {
                    if (get.IsSuccessStatusCode)
                    {
                        using var док = JsonDocument.Parse(get.Content.ReadAsStringAsync().GetAwaiter().GetResult());
                        if (док.RootElement.TryGetProperty("sha", out var ш)) sha = ш.GetString();
                    }
                }

                var тело = new Dictionary<string, object?>
                {
                    ["message"] = сообщение,
                    ["content"] = Convert.ToBase64String(содержимое),
                    ["branch"] = _ветка,
                };
                if (sha is not null) тело["sha"] = sha;

                using var put = _http.PutAsync(Адрес(путьВРепо),
                        new StringContent(JsonSerializer.Serialize(тело), Encoding.UTF8, "application/json"))
                    .GetAwaiter().GetResult();

                if (!put.IsSuccessStatusCode)
                {
                    ПоследняяОшибка = $"{(int)put.StatusCode} {путьВРепо}: " +
                                      put.Content.ReadAsStringAsync().GetAwaiter().GetResult();
                    return false;
                }

                ПоследняяОшибка = null;
                ПоследнееСохранение = DateTime.Now.ToString("dd.MM.yyyy HH:mm:ss");
                return true;
            }
            catch (Exception ex)
            {
                ПоследняяОшибка = ex.Message;
                return false;
            }
        }
    }

    /// <summary>Скачать файл из репозитория (null — если нет или ошибка).</summary>
    public byte[]? Скачать(string путьВРепо)
    {
        if (!Включена) return null;
        lock (_блок)
        {
            try
            {
                using var get = _http.GetAsync(Адрес(путьВРепо) + "?ref=" + Uri.EscapeDataString(_ветка)).GetAwaiter().GetResult();
                if (!get.IsSuccessStatusCode) return null;

                using var док = JsonDocument.Parse(get.Content.ReadAsStringAsync().GetAwaiter().GetResult());
                if (!док.RootElement.TryGetProperty("content", out var c)) return null;

                var base64 = (c.GetString() ?? "").Replace("\n", "").Replace("\r", "");
                return Convert.FromBase64String(base64);
            }
            catch { return null; }
        }
    }

    /// <summary>Список имён файлов в папке репозитория.</summary>
    public List<string> СписокФайлов(string папкаВРепо)
    {
        var список = new List<string>();
        if (!Включена) return список;
        lock (_блок)
        {
            try
            {
                using var get = _http.GetAsync(Адрес(папкаВРепо) + "?ref=" + Uri.EscapeDataString(_ветка)).GetAwaiter().GetResult();
                if (!get.IsSuccessStatusCode) return список;

                using var док = JsonDocument.Parse(get.Content.ReadAsStringAsync().GetAwaiter().GetResult());
                if (док.RootElement.ValueKind != JsonValueKind.Array) return список;

                foreach (var э in док.RootElement.EnumerateArray())
                {
                    if (э.TryGetProperty("name", out var н) && э.TryGetProperty("type", out var т) && т.GetString() == "file")
                        список.Add(н.GetString() ?? "");
                }
            }
            catch { }
        }
        return список;
    }
}
