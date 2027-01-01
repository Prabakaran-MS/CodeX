namespace CoreX.BankServer;

using System.Reflection;
using System.Runtime.Loader;
using CoreX.Aegis.Identity;
using CoreX.BankServer.Plugins;
using CoreX.Vectra.Contracts.Commands;
using CoreX.Vectra.Registry;
using CoreX.Vectra.Validation;
using VectraTypeConverter = CoreX.Vectra.Binding.TypeConverter;

internal sealed class BankPluginRegistry
{
    private readonly Dictionary<string, IBankCommandPlugin> _legacy = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, DeclarativeBankCommand> _commands = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> _owners = new(StringComparer.OrdinalIgnoreCase);

    public BankPluginRegistry(IServiceProvider services, string? configuredPaths)
    {
        if (string.IsNullOrWhiteSpace(configuredPaths)) return;
        var declarativeTypes = new List<Type>();
        foreach (string path in configuredPaths.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            string fullPath = Path.GetFullPath(path);
            if (!File.Exists(fullPath))
                throw new FileNotFoundException("Configured bank plugin was not found.", fullPath);
            Assembly assembly = AssemblyLoadContext.Default.LoadFromAssemblyPath(fullPath);
            Type[] types = assembly.GetTypes().Where(type => !type.IsAbstract && !type.IsInterface &&
                (typeof(IBankCommandPlugin).IsAssignableFrom(type) || typeof(IBankDeclarativeCommand).IsAssignableFrom(type))).ToArray();
            if (types.Length == 0)
                throw new InvalidOperationException($"No bank command plugins were found in '{fullPath}'.");
            foreach (Type type in types)
            {
                if (typeof(IBankCommandPlugin).IsAssignableFrom(type) && typeof(IBankDeclarativeCommand).IsAssignableFrom(type))
                    throw new InvalidOperationException($"Plugin '{type.FullName}' cannot implement both bank plugin contracts.");
                if (typeof(IBankDeclarativeCommand).IsAssignableFrom(type))
                {
                    if (type.GetCustomAttribute<CommandDescriptorAttribute>(inherit: false) is null)
                        throw new InvalidOperationException($"Plugin '{type.FullName}' must declare a command descriptor.");
                    declarativeTypes.Add(type);
                    continue;
                }

                var plugin = (IBankCommandPlugin)ActivatorUtilities.CreateInstance(services, type);
                if (!ValidSegment(plugin.Command) || IsBuiltIn(plugin.Command) || !ValidPermission(plugin.RequiredPermission))
                    throw new InvalidOperationException($"Invalid command or permission in plugin '{type.FullName}'.");
                if (!_legacy.TryAdd(plugin.Command, plugin))
                    throw new InvalidOperationException($"Duplicate bank plugin command '{plugin.Command}'.");
            }
        }

        var discovered = new CommandDescriptorProvider().GetDescriptors(declarativeTypes);
        if (!discovered.Success)
            throw new InvalidOperationException(string.Join(Environment.NewLine, discovered.Errors.Select(error => error.Message)));
        foreach (CommandDescriptor descriptor in discovered.Value!)
        {
            Type type = descriptor.HandlerType!;
            var path = descriptor.Signature.Path;
            if (path.Count != 2 || !path.All(ValidSegment) || IsBuiltIn(path[0]) || _legacy.ContainsKey(path[0]))
                throw new InvalidOperationException($"Plugin '{type.FullName}' must declare a unique non-built-in owner and an operation.");
            var plugin = (IBankDeclarativeCommand)ActivatorUtilities.CreateInstance(services, type);
            if (!ValidPermission(plugin.RequiredPermission))
                throw new InvalidOperationException($"Invalid permission in plugin '{type.FullName}'.");
            var options = type.GetCustomAttributes<OptionDescriptorAttribute>(inherit: false).ToArray();
            var errors = new OptionValidator().Validate(options);
            if (errors.Count != 0)
                throw new InvalidOperationException($"{type.FullName}: {string.Join("; ", errors.Select(error => error.Message))}");
            var command = new DeclarativeBankCommand(descriptor, plugin, options);
            if (!_commands.TryAdd(Key(path[0], path[1]), command))
                throw new InvalidOperationException($"Duplicate bank plugin operation '{path[0]} {path[1]}'.");
            _owners.Add(path[0]);
        }
    }

    public bool TryGetLegacy(string command, out IBankCommandPlugin? plugin) => _legacy.TryGetValue(command, out plugin);
    public bool HasOwner(string command) => _owners.Contains(command);
    public bool TryGetOperation(string command, string? operation, out DeclarativeBankCommand? result) =>
        _commands.TryGetValue(Key(command, operation ?? ""), out result);

    private static string Key(string owner, string operation) => owner + "\n" + operation;
    private static bool ValidSegment(string? value) => !string.IsNullOrWhiteSpace(value) &&
        value.All(character => char.IsAsciiLetterOrDigit(character) || character is '-' or '_');
    private static bool IsBuiltIn(string command) =>
        new[] { "customers", "accounts", "ledger" }.Contains(command, StringComparer.OrdinalIgnoreCase);
    private static bool ValidPermission(string? permission) =>
        permission is "bank.read" or "bank.write" or "bank.manage" or "bank.customer";
}

internal sealed class DeclarativeBankCommand
{
    private readonly Dictionary<string, (OptionDescriptorAttribute Descriptor, Type Type)> _options =
        new(StringComparer.OrdinalIgnoreCase);
    private readonly VectraTypeConverter _converter = new();

    public DeclarativeBankCommand(CommandDescriptor descriptor, IBankDeclarativeCommand handler, IEnumerable<OptionDescriptorAttribute> options)
    {
        Descriptor = descriptor;
        Handler = handler;
        foreach (OptionDescriptorAttribute option in options)
        {
            if (string.Equals(option.Name, "subcommand", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(option.Name, BankCommandContext.PrincipalParameter, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException($"Plugin '{descriptor.HandlerType}' declares reserved option '{option.Name}'.");
            Type? type = ResolveType(option.OptionTypeName);
            if (type is null || !_converter.CanConvert(type))
                throw new InvalidOperationException($"Plugin '{descriptor.HandlerType}' has an unsupported option type '{option.OptionTypeName}'.");
            _options.Add(option.Name, (option, type));
        }
    }

    public CommandDescriptor Descriptor { get; }
    public IBankDeclarativeCommand Handler { get; }

    public (IReadOnlyDictionary<string, object?>? Parameters, string? Error) Bind(IQueryCollection query, UserPrincipal principal)
    {
        var parameters = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
        {
            [BankCommandContext.PrincipalParameter] = principal
        };
        foreach (var pair in query)
        {
            if (string.Equals(pair.Key, "subcommand", StringComparison.OrdinalIgnoreCase)) continue;
            if (!_options.TryGetValue(pair.Key, out var option))
                return (null, $"Unknown option '{pair.Key}'.");
            bool multiple = option.Descriptor.BehaviorFlags.HasFlag(BehaviorFlags.AllowMultiple);
            if (!multiple && pair.Value.Count != 1)
                return (null, $"Option '{option.Descriptor.Name}' must be supplied once.");
            var values = new List<object?>();
            foreach (string? value in pair.Value)
            {
                if (string.IsNullOrEmpty(value) && !option.Descriptor.BehaviorFlags.HasFlag(BehaviorFlags.AllowEmpty))
                    return (null, $"Option '{option.Descriptor.Name}' cannot be empty.");
                if (!_converter.TryConvert(value, option.Type, out object? converted, out string? error))
                    return (null, $"Option '{option.Descriptor.Name}': {error}");
                values.Add(converted);
            }
            parameters.Add(option.Descriptor.Name, multiple ? values.ToArray() : values[0]);
        }
        foreach (var option in _options.Values)
        {
            if (option.Descriptor.BehaviorFlags.HasFlag(BehaviorFlags.Required) &&
                !parameters.ContainsKey(option.Descriptor.Name))
                return (null, $"Required option '{option.Descriptor.Name}' was not supplied.");
        }
        return (parameters, null);
    }

    private static Type? ResolveType(string name) => name.Trim().ToLowerInvariant() switch
    {
        "string" or "system.string" => typeof(string),
        "bool" or "boolean" or "system.boolean" => typeof(bool),
        "byte" or "system.byte" => typeof(byte),
        "short" or "int16" or "system.int16" => typeof(short),
        "int" or "int32" or "system.int32" => typeof(int),
        "long" or "int64" or "system.int64" => typeof(long),
        "float" or "single" or "system.single" => typeof(float),
        "double" or "system.double" => typeof(double),
        "decimal" or "system.decimal" => typeof(decimal),
        _ => Type.GetType(name, throwOnError: false, ignoreCase: true)
    };
}
