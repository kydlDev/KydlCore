// ICommand.cs - a request whose handler answers with a typed OperationResponse.

namespace KydlCore.Core;

/// <summary>
///     Kydl.Core (Architecture V2, SteveTheTroll D-169): a meaningful request (tame this troll, send it home, farm
///     this) whose handler answers with an OperationResponse of TResult. Internal calculations stay plain methods; only
///     requests become commands. Commands are immutable data.
/// </summary>
// S2326 accepted (KydlCore D-187, user 2026-12-08 'yes, you can do all'): TResult is a phantom type - it ties a command
// to its OperationResponse<TResult> at compile time (CommandDispatcher.Dispatch); removing it breaks every mod's
// commands.
#pragma warning disable S2326
public interface ICommand<TResult>
{
}
#pragma warning restore S2326

