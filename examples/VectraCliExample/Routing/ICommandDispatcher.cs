using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using CoreX.Vectra.Contracts.Results;

namespace VectraCliExample.Routing;

internal interface ICommandDispatcher
{
    IReadOnlyCollection<CliCommandRoute> Commands { get; }

    Task<VectraResult> DispatchAsync(string input, CancellationToken cancellationToken = default);
}