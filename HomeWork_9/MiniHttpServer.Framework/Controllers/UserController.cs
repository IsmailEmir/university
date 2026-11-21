using MiniHttpServer.Framework.Attributes;
using MiniHttpServer.Framework.Results;

namespace MiniHttpServer.Framework.Controllers;

[Controller("user")]
public class UserController : BaseController
{
    [HttpGet("profile")]
    [Authorize]
    public IHttpResult Profile()
    {
        return Html("<h1>Личный кабинет</h1>");
    }
}
