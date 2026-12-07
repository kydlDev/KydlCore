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
    private readonly Dictionary<Type, object> _handlers = new();
    private readonly Action<string> _trace;

    public CommandDispatcher(Action<string> trace = null)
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
            bool returnedAt30 = Handles(typeof(TCommand));
            if (CoreLog.On)
            {
                CoreLog.Verbose($"CommandDispatcher.Register: returns {CoreLog.Shown(returnedAt30)} (line 30)");
            }

            return returnedAt30;
        }
    }

    public bool Handles(Type commandType)
    {
        bool handles = commandType != null && _handlers.ContainsKey(commandType);
        if (CoreLog.Due("CommandDispatcher.Handles", 2d))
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

        if (command == null)
        {
            OperationResponse<TResult> returnedAt39 =
                Done("null", OperationResponse<TResult>.Failed("no command given"));
            if (CoreLog.On)
            {
                CoreLog.Verbose($"CommandDispatcher.Dispatch: returns {CoreLog.Shown(returnedAt39)} (line 39)");
            }

            return returnedAt39;
        }

        Type type = command.GetType();
        object entry;
        if (!_handlers.TryGetValue(type, out entry))
        {
            OperationResponse<TResult> returnedAt42 = Done(type.Name,
                OperationResponse<TResult>.Failed($"no handler registered for {type.Name}"));
            if (CoreLog.On)
            {
                CoreLog.Verbose($"CommandDispatcher.Dispatch: returns {CoreLog.Shown(returnedAt42)} (line 42)");
            }

            return returnedAt42;
        }

        var route = entry as Func<ICommand<TResult>, OperationResponse<TResult>>;
        if (route == null)
        {
            OperationResponse<TResult> returnedAt44 = Done(type.Name,
                OperationResponse<TResult>.Failed($"the handler of {type.Name} answers another result type"));
            if (CoreLog.On)
            {
                CoreLog.Verbose($"CommandDispatcher.Dispatch: returns {CoreLog.Shown(returnedAt44)} (line 44)");
            }

            return returnedAt44;
        }

        try
        {
            {
                OperationResponse<TResult> returnedAt47 = Done(type.Name, route(command));
                if (CoreLog.On)
                {
                    CoreLog.Verbose($"CommandDispatcher.Dispatch: returns {CoreLog.Shown(returnedAt47)} (line 47)");
                }

                return returnedAt47;
            }
        }
        catch (InvalidCastException e)
        {
            {
                OperationResponse<TResult> returnedAt51 = Done(type.Name,
                    OperationResponse<TResult>.Failed(
                        $"handler of {type.Name} got the wrong command type: {e.Message}"));
                if (CoreLog.On)
                {
                    CoreLog.Verbose($"CommandDispatcher.Dispatch: returns {CoreLog.Shown(returnedAt51)} (line 51)");
                }

                return returnedAt51;
            }
        }
        catch (Exception
               e) // last resort: a handler bug must not escape into the game loop; the reason names the exception
        {
            {
                OperationResponse<TResult> returnedAt55 = Done(type.Name,
                    OperationResponse<TResult>.Failed($"handler of {type.Name} threw {e.GetType().Name}: {e.Message}"));
                if (CoreLog.On)
                {
                    CoreLog.Verbose($"CommandDispatcher.Dispatch: returns {CoreLog.Shown(returnedAt55)} (line 55)");
                }

                return returnedAt55;
            }
        }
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
            OperationResponse<TResult> returnedAt63 = response;
            if (CoreLog.On)
            {
                CoreLog.Verbose($"CommandDispatcher.Done: returns {CoreLog.Shown(returnedAt63)} (line 63)");
            }

            return returnedAt63;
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
