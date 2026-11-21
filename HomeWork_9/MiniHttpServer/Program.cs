using DotNetEnv;
using MiniHttpServer.Framework.Authentication;
using MiniHttpServer.Framework.Controllers;
using MiniHttpServer.Framework.Handlers;
using MiniHttpServer.Framework.Http;
using MiniHttpServer.Framework.Registry;
using MiniHttpServer.Services.Authentication;

Env.Load();

var registry = new ControllerRegistry();
registry.RegisterFactory(typeof(Auth), () => new Auth());
registry.RegisterFactory(typeof(TestController), () => new TestController());
registry.RegisterFactory(typeof(UserController), () => new UserController());
registry.RegisterFactory(typeof(CookieController), () => new CookieController());
registry.Build();

IUserSessionService sessionService = new UserSessionService();

var notFoundHandler = new NotFoundHandler();
var controllerHandler = new ControllerHandler(registry, notFoundHandler, sessionService);
var fileHandler = new StaticFileHandler(controllerHandler);

var server = new HttpServer(fileHandler);

server.Run();
