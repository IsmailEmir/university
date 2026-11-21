using System.Net;
using System.Reflection;
using MiniHttpServer.Framework.Abstractions;
using MiniHttpServer.Framework.Authentication;
using MiniHttpServer.Framework.Attributes;
using MiniHttpServer.Framework.Controllers;
using MiniHttpServer.Framework.Http;
using MiniHttpServer.Framework.Results;

namespace MiniHttpServer.Framework.Handlers;

public class ControllerHandler : IRequestHandler
{
    private readonly IControllerRegistry _registry;
    private readonly IRequestHandler _successor;
    private readonly IUserSessionService _sessionService;

    public ControllerHandler(
        IControllerRegistry registry,
        IRequestHandler successor,
        IUserSessionService sessionService)
    {
        _registry = registry;
        _successor = successor;
        _sessionService = sessionService;
    }

    public async Task<bool> HandleAsync(HttpListenerContext context)
    {
        string path = context.Request.Url?.AbsolutePath.Trim('/') ?? "/";
        string httpMethod = context.Request.HttpMethod.ToUpper();
        var response = context.Response;

        try
        {
            if (path.Contains("."))
            {
                return await _successor.HandleAsync(context);
            }

            var pathParts = path.Split('/', StringSplitOptions.RemoveEmptyEntries);
            string controllerRoute = pathParts.Length > 0 ? pathParts[0] : "";
            string actionName = pathParts.Length > 1 ? pathParts[1] : "";

            if (!_registry.HasRoute(controllerRoute))
            {
                return await _successor.HandleAsync(context);
            }

            if (!_registry.TryResolve(controllerRoute, actionName, httpMethod, out var descriptor))
            {
                await HttpResponseWriter.WriteAsync(response, 405, "text/plain; charset=utf-8", "405 Method Not Allowed");
                return true;
            }

            var controller = (BaseController)Activator.CreateInstance(descriptor.ControllerType)!;
            controller.Initialize(context, _sessionService);

            if (!IsAuthorized(context, descriptor.ControllerType, descriptor.Method))
            {
                context.Response.StatusCode = 401;
                context.Response.Close();
                return true;
            }

            object?[] args = await ParameterBinder.BindAsync(context.Request, descriptor.Parameters);
            object? result = descriptor.Method.Invoke(controller, args);

            if (result is Task task)
            {
                await task;
                var resultProperty = task.GetType().GetProperty("Result");
                result = resultProperty?.GetValue(task);
            }

            if (result is IHttpResult httpResult)
            {
                await httpResult.ExecuteAsync(response);
                return true;
            }

            if (result is IActionResult actionResult)
            {
                await actionResult.ExecuteAsync(context);
                return true;
            }

            await HttpResponseWriter.WriteAsync(response, 200, "text/plain; charset=utf-8", result?.ToString() ?? "OK");
            return true;
        }
        catch (InvalidCastException)
        {
            await TryWriteErrorAsync(response, 400, "400 Bad Request");
            return true;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[ERROR IN ControllerHandler.cs] {ex}");
            await TryWriteErrorAsync(response, 500, "500 Internal Server Error");
            return true;
        }
    }

    private bool IsAuthorized(
        HttpListenerContext context,
        Type controllerType,
        MethodInfo method)
    {
        bool requiresAuthorization =
            controllerType.IsDefined(typeof(AuthorizeAttribute), true)
            || method.IsDefined(typeof(AuthorizeAttribute), true);

        if (!requiresAuthorization)
        {
            return true;
        }

        string? sessionId = context.Request.Cookies["sessionId"]?.Value;

        int? userId = _sessionService.GetUserId(sessionId);

        return userId.HasValue;
    }

    private static async Task TryWriteErrorAsync(HttpListenerResponse response, int statusCode, string body)
    {
        try
        {
            await HttpResponseWriter.WriteAsync(response, statusCode, "text/plain; charset=utf-8", body);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[ERROR WHILE WRITING RESPONSE] {ex.Message}");
        }
    }
}
