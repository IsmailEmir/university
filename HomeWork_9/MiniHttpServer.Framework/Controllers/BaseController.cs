using System.Collections.Specialized;
using System.Net;
using MiniHttpServer.Framework.Authentication;
using MiniHttpServer.Framework.Results;

namespace MiniHttpServer.Framework.Controllers;

public abstract class BaseController
{
    protected HttpListenerContext Context { get; private set; }
        = null!;

    protected IUserSessionService SessionService
    {
        get;
        private set;
    } = null!;

    public NameValueCollection Headers => Context?.Request.Headers ?? new NameValueCollection();

    public NameValueCollection Query => Context?.Request.QueryString ?? new NameValueCollection();

    /// <summary>
    /// Инициализирует контроллер для текущего запроса.
    /// </summary>
    /// <param name="context">
    /// Контекст HTTP-запроса.
    /// </param>
    /// <param name="sessionService">
    /// Сервис пользовательских сеансов.
    /// </param>
    public void Initialize(
        HttpListenerContext context,
        IUserSessionService sessionService)
    {
        Context = context;
        SessionService = sessionService;
    }

    internal void SetContext(HttpListenerContext context)
    {
        Context = context;
    }

    protected IHttpResult Html(string html) => new HtmlResult(html);

    protected IHttpResult Json(object data) => new JsonResult(data);

    protected IHttpResult Text(string text, HttpStatusCode statusCode = HttpStatusCode.OK) => new TextResult(text, statusCode);

    protected IHttpResult Page(string templatePath, object dataModel) => new PageResult(templatePath, dataModel);
}
