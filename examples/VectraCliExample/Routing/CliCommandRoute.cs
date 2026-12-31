using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using CoreX.Vectra.Contracts.Abstractions;
using CoreX.Vectra.Contracts.Commands;

namespace VectraCliExample.Routing;

internal sealed record CliCommandRoute(CommandDescriptor Descriptor, ICommandHandler Handler)
{
	public string Name => string.Join(' ', Descriptor.Signature.Path);

	public string Description => Descriptor.Description ?? Descriptor.DisplayName ?? Name;

	public IReadOnlyList<OptionDescriptorAttribute> Options =>
		Handler.GetType().GetCustomAttributes<OptionDescriptorAttribute>(inherit: false).ToArray();
}