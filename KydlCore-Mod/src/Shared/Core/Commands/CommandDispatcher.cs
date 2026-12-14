// CommandDispatcher.cs - routes a command to the one handler registered for its type.

using System;
using System.Collections.Generic;

namespace KydlCore.Core;

/// <summary>
///     Kydl.Core (Architecture V2, SteveTheTroll D-169): routes a command to the one handler registered for its type.
///     No message bus, no queue, no events: a request is handled at once on the caller's thread and the caller gets the
///     typed response. A missing handler or a throwing handler is a Failed response (never an exception for the
///     caller). Game-free; the optional trace sink (ModLog.Verbose in game) gets one line per dispatch.
/// </summary>
public sealed class CommandDispatcher
{
    private const string LogCommandDispatcherCommandDispatcherTraceNone = "CommandDispatcher.CommandDispatcher(): trace=<none>";

    private readonly Dictionary<Type, object> _handlers = new();
    private readonly Action<string> _trace;

    /// A dispatcher without a trace sink (its lines go to the debug log only).
    public CommandDispatcher() : this(null)
    {
        if (CoreLog.On)
        {
            CoreLog.Verbose(LogCommandDispatcherCommandDispatcherTraceNone);
        }
    }

    public CommandDispatcher(Action<string> trace)
    {
        if (CoreLog.On)
        {
            CoreLog.Verbose($"CommandDispatcher.CommandDispatcher(trace={(trace == null ? "<none>" : "<set>")})");
        }

        _trace = trace;
    }

    /// How many command types have a handler.
    public int Count => _handlers.Count;

    /// Registers (or replaces) the handler of TCommand. Expected outcome: a handler is registered for TCommand.
    public bool Register<TCommand, TResult>(ICommandHandler<TCommand, TResult> handler)
        where TCommand : ICommand<TResult>
    {
        if (CoreLog.On)
        {
            CoreLog.Verbose($"CommandDispatcher.Register(handler={CoreLog.Shown(handler)})");
        }

        if (handler == null)
        {
            throw new ArgumentNullException("handler");
        }

        Func<ICommand<TResult>, OperationResponse<TResult>> route = c => handler.Handle((TCommand)c);
        bool replaced = _handlers.ContainsKey(typeof(TCommand));
        _handlers[typeof(TCommand)] = route;
        Trace(
            $"CommandDispatcher: {(replaced ? "replaced" : "registered")} the handler of {typeof(TCommand).Name} " +
            $"({_handlers.Count} command types)");
        {
            bool handlesResult = Handles(typeof(TCommand));
            if (CoreLog.On)
            {
                CoreLog.Verbose($"CommandDispatcher.Register: returns {CoreLog.Shown(handlesResult)} (line 30)");
            }

            return handlesResult;
        }
    }

    public bool Handles(Type commandType)
    {
        bool handles = commandType != null && _handlers.ContainsKey(commandType);
        if (CoreLog.Due("CommandDispatcher.Handles", CoreLog.Brief))
        {
            CoreLog.Verbose(
                $"CommandDispatcher.Handles (one in 2 s, D-147): type={commandType?.Name ?? "<none>"} -> {handles}");
        }

        return handles;
    }

    /// Handles the command. Expected outcome: the handler's response; Failed for a null command, a command type without
    /// a handler, or a handler that threw.
    public OperationResponse<TResult> Dispatch<TResult>(ICommand<TResult> command)
    {
        if (CoreLog.On)
        {
            CoreLog.Verbose($"CommandDispatcher.Dispatch(command={CoreLog.Shown(command)})");
        }

        OperationResponse<TResult> response = command == null
            ? Done("null", OperationResponse<TResult>.Failed("no command given"))
            : Route(command);
        if (CoreLog.On)
        {
            CoreLog.Verbose($"CommandDispatcher.Dispatch: returns {CoreLog.Shown(response)}");
        }

        return response;
    }

    /// Finds the handler of the command's type and runs it. Expected outcome: the handler's response; Failed when no
    /// handler of this result type is registered.
    private OperationResponse<TResult> Route<TResult>(ICommand<TResult> command)
    {
        Type type = command.GetType();
        _handlers.TryGetValue(type, out object entry);
        var route = entry as Func<ICommand<TResult>, OperationResponse<TResult>>;
        OperationResponse<TResult> response;
        if (entry == null)
        {
            response = Done(type.Name, OperationResponse<TResult>.Failed($"no handler registered for {type.Name}"));
        }
        else if (route == null)
        {
            response = Done(type.Name,
                OperationResponse<TResult>.Failed($"the handler of {type.Name} answers another result type"));
        }
        else
        {
            response = Run(type, route, command);
        }

        if (CoreLog.On)
        {
            CoreLog.Verbose(
                $"CommandDispatcher.Route: type={type.Name}, handler={(entry == null ? "<none>" : "<set>")}, " +
                $"returns {CoreLog.Shown(response)}");
        }

        return response;
    }

    /// Runs one handler. Expected outcome: the handler's response; Failed when it threw (the reason names the
    /// exception).
    private OperationResponse<TResult> Run<TResult>(Type type,
        Func<ICommand<TResult>, OperationResponse<TResult>> route, ICommand<TResult> command)
    {
        OperationResponse<TResult> response;
        try
        {
            response = Done(type.Name, route(command));
        }
        catch (InvalidCastException e)
        {
            CoreLog.Verbose(
                $"CommandDispatcher.Run: {e.GetType().FullName} in the handler of {type.Name}: {e.Message} - " +
                "answering Failed");
            response = Done(type.Name,
                OperationResponse<TResult>.Failed($"handler of {type.Name} got the wrong command type: {e.Message}"));
        }
        catch (Exception e) // last resort: a handler bug must not escape into the game loop
        {
            CoreLog.Verbose(
                $"CommandDispatcher.Run: {e.GetType().FullName} in the handler of {type.Name}: {e.Message} - " +
                "answering Failed");
            response = Done(type.Name,
                OperationResponse<TResult>.Failed($"handler of {type.Name} threw {e.GetType().Name}: {e.Message}"));
        }

        if (CoreLog.On)
        {
            CoreLog.Verbose($"CommandDispatcher.Run: returns {CoreLog.Shown(response)}");
        }

        return response;
    }

    private OperationResponse<TResult> Done<TResult>(string command, OperationResponse<TResult> response)
    {
        if (CoreLog.On)
        {
            CoreLog.Verbose(
                $"CommandDispatcher.Done(command={CoreLog.Shown(command)}, response={CoreLog.Shown(response)})");
        }

        Trace($"CommandDispatcher: {command} -> {response}");
        {
            OperationResponse<TResult> done = response;
            if (CoreLog.On)
            {
                CoreLog.Verbose($"CommandDispatcher.Done: returns {CoreLog.Shown(done)} (line 63)");
            }

            return done;
        }
    }

    private void Trace(string line)
    {
        if (_trace != null)
        {
            _trace(line);
        }
        else if (CoreLog.On)
        {
            // no trace sink given: the line still reaches the debug log
            CoreLog.Verbose($"{line} (no trace sink)");
        }
        else
        {
            // no trace sink and debug logging off: the line is dropped
        }
    }
}
