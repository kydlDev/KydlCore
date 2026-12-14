// ICommand.cs - a request whose handler answers with a typed OperationResponse.

using System;

namespace KydlCore.Core;

/// <summary>
///     Kydl.Core (Architecture V2, SteveTheTroll D-169): a meaningful request (tame this troll, send it home, farm
///     this) whose handler answers with an OperationResponse of TResult. Internal calculations stay plain methods; only
///     requests become commands. Commands are immutable data.
/// </summary>
public interface ICommand<TResult>
{
    /// <summary>The type of the answer: ties the command to its OperationResponse of TResult (S2326: TResult is used).</summary>
    Type ResultType { get; }
}
