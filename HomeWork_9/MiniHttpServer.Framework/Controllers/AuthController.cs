using System.Net;
using MiniHttpServer.Framework.Attributes;
using MiniHttpServer.Framework.Results;

namespace MiniHttpServer.Framework.Controllers;

[Controller("auth")]
public class Auth : BaseController
{
    [HttpPost("login")]
    public IHttpResult Login(string login, string password)
    {
        const string testLogin = "student";
        const string testPassword = "test123";

        if (login != testLogin ||
            password != testPassword)
        {
            return new JsonResult(
                new
                {
                    Success = false,
                    Message = "Неверный логин или пароль"
                },
                401);
        }

        int userId = 1;

        string sessionId =
            SessionService.CreateSession(userId);

        var cookie = new Cookie(
            "sessionId",
            sessionId,
            "/")
        {
            HttpOnly = true,
            Secure = Context.Request.IsSecureConnection,
            Expires = DateTime.UtcNow.AddMinutes(30)
        };

        Context.Response.SetCookie(cookie);

        return Json(new
        {
            Success = true,
            Message = "Вход выполнен"
        });
    }

    [HttpPost("logout")]
    public IHttpResult Logout()
    {
        string? sessionId =
            Context.Request.Cookies["sessionId"]?.Value;

        SessionService.RemoveSession(sessionId);

        var cookie = new Cookie(
            "sessionId",
            string.Empty,
            "/")
        {
            HttpOnly = true,
            Secure = Context.Request.IsSecureConnection,
            Expires = DateTime.UtcNow.AddDays(-1)
        };

        Context.Response.SetCookie(cookie);

        return Json(new
        {
            Success = true,
            Message = "Выход выполнен"
        });
    }
}
