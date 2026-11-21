using System.Reflection;

namespace MiniHttpServer.Framework.Registry;

public class ActionDescriptor
{
    public MethodInfo Method { get; }
    public string Verb { get; }
    public ParameterInfo[] Parameters { get; }
    public object Controller { get; }
    public Type ControllerType { get; }

    public ActionDescriptor(MethodInfo method, string verb, object controller, Type controllerType)
    {
        Method = method;
        Verb = verb;
        Controller = controller;
        ControllerType = controllerType;
        Parameters = method.GetParameters();
    }
}
