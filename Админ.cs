using System.Security.Cryptography;
using System.Text;

namespace Porty;

/// <summary>Проверка «я админ» по cookie (та же, что ставит страница /админ).</summary>
public static class Админ
{
    public const string Кука = "porty_admin";

    public static string Хэш(string пароль) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes("porty-admin:" + пароль)));

    public static bool Вход(HttpContext ctx, Хранилище х) =>
        ctx.Request.Cookies.TryGetValue(Кука, out var з) && з == Хэш(х.Настройки.ПарольАдмина);
}
