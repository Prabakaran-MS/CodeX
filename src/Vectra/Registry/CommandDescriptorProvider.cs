namespace CoreX.Vectra.Registry;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using CoreX.Vectra.Contracts.Abstractions;
using CoreX.Vectra.Contracts.Commands;
using CoreX.Vectra.Contracts.Results;

/// <summary>Discovers command descriptors declared on runner classes.</summary>
public sealed class CommandDescriptorProvider : ICommandDescriptorProvider
{
	/// <inheritdoc />
	public VectraOperationResult<IReadOnlyList<CommandDescriptor>> GetDescriptors(Assembly assembly)
	{
		ArgumentNullException.ThrowIfNull(assembly);
		return GetDescriptors(assembly.GetTypes());
	}

	/// <summary>Discovers descriptors from an explicitly selected set of runner types.</summary>
	public VectraOperationResult<IReadOnlyList<CommandDescriptor>> GetDescriptors(IEnumerable<Type> types)
	{
		ArgumentNullException.ThrowIfNull(types);

		var descriptors = new List<CommandDescriptor>();
		var errors = new List<VectraError>();
		foreach (var type in types.OrderBy(type => type.FullName, StringComparer.Ordinal))
		{
			var metadata = type.GetCustomAttribute<CommandDescriptorAttribute>();
			if (metadata is null)
				continue;

			if (!typeof(IDeclarativeRunner).IsAssignableFrom(type) || type.IsAbstract || type.ContainsGenericParameters)
			{
				errors.Add(CreateMetadataError(type, "A command descriptor must be declared on a concrete IDeclarativeRunner."));
				continue;
			}

			var ownersAttribute = type.GetCustomAttribute<CommandOwnersAttribute>();
			var owners = ownersAttribute?.Owners ?? Array.Empty<string>();
			if (ownersAttribute is null || owners.Count == 0)
			{
				throw new InvalidOperationException(
					$"{type.FullName}: A declarative command must declare at least one command owner.");
			}

			if (!IsValidSegment(metadata.Name) || owners.Any(owner => !IsValidSegment(owner)))
			{
				errors.Add(CreateMetadataError(type, "Command names and owners must be non-empty path segments."));
				continue;
			}

			descriptors.Add(new CommandDescriptor
			{
				Signature = new CommandSignature { Path = owners.Append(metadata.Name).ToArray() },
				DisplayName = metadata.DisplayName,
				Description = metadata.Description,
				Type = metadata.Type,
				HandlerType = type
			});
		}

		var duplicates = descriptors
			.GroupBy(descriptor => string.Join(" ", descriptor.Signature.Path), StringComparer.OrdinalIgnoreCase)
			.Where(group => group.Count() > 1);
		foreach (var duplicate in duplicates)
		{
			errors.Add(new VectraError
			{
				Code = VectraErrorCodes.InvalidCommandMetadata,
				Message = $"Multiple runners declare the command path '{duplicate.Key}'."
			});
		}

		return errors.Count == 0
			? VectraOperationResult<IReadOnlyList<CommandDescriptor>>.Succeeded(descriptors.AsReadOnly())
			: VectraOperationResult<IReadOnlyList<CommandDescriptor>>.Failed(errors);
	}

	private static bool IsValidSegment(string segment) =>
		!string.IsNullOrWhiteSpace(segment) && !segment.Any(char.IsWhiteSpace);

	private static VectraError CreateMetadataError(Type type, string message) => new()
	{
		Code = VectraErrorCodes.InvalidCommandMetadata,
		Message = $"{type.FullName}: {message}"
	};
}
