// EventTools.cs - builds an event handler of a type that is only known at run time (the built mod DLL is reached by
// reflection)

using System;
using System.Linq;
using System.Linq.Expressions;

namespace KydlCore.Tests;

/// <summary>
///     Makes a delegate of the handler type of an event (EventHandler, EventHandler of some data class) that calls
///     <paramref name="body" /> with the arguments the event was raised with. Expected outcome: raising the event runs
///     the body with (sender, data).
/// </summary>
internal static class EventTools
{
    internal static Delegate Handler(Type handlerType, Action<object[]> body)
    {
        ParameterExpression[] ps = handlerType.GetMethod("Invoke").GetParameters()
            .Select(p => Expression.Parameter(p.ParameterType)).ToArray();
        Expression pack =
            Expression.NewArrayInit(typeof(object), ps.Select(p => Expression.Convert(p, typeof(object))));
        return Expression.Lambda(handlerType, Expression.Invoke(Expression.Constant(body), pack), ps).Compile();
    }
}
