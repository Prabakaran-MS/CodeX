using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Threading;
using System.Threading.Tasks;
using CoreX.Vectra.Contracts.Abstractions;
using CoreX.Vectra.Contracts.Commands;
using CoreX.Vectra.Contracts.Requests;
using CoreX.Vectra.Contracts.Results;
using CoreX.Vectra.Execution;
using CoreX.Vectra.Registry;
using VectraExecutionContext = CoreX.Vectra.Execution.ExecutionContext;
using Xunit;

namespace Vectra.Tests.Discovery;

public sealed class CommandDescriptorProviderTests
{
    [Fact]
    public void GetDescriptors_UsesOwnerPathAndRunnerMetadata()
    {
        var result = new CommandDescriptorProvider().GetDescriptors(Assembly.GetExecutingAssembly());

        Assert.True(result.Success);
        var descriptor = Assert.Single(result.Value!, item => item.HandlerType == typeof(Cmd7Runner));
        Assert.Equal(new[] { "grp3", "cmd7" }, descriptor.Signature.Path);
        Assert.Equal("Command 7", descriptor.DisplayName);
        Assert.Equal(CommandTypes.Leaf, descriptor.Type);
    }

    [Fact]
    public void GetDescriptors_ThrowsWhenRunnerHasNoCommandOwners()
    {
        var assembly = CreateRunnerAssemblyWithoutOwners();

        var exception = Assert.Throws<InvalidOperationException>(
            () => new CommandDescriptorProvider().GetDescriptors(assembly));

        Assert.Contains("at least one command owner", exception.Message);
    }

    [Fact]
    public async Task CommandRunner_AdaptsTypedContextAndResult()
    {
        var runner = new AdapterRunner(new TestRunnerAdapter());
        var context = new VectraExecutionContext(
            new VectraRequest(),
            new CommandDescriptor(),
            new Dictionary<string, object?>());

        var result = await runner.HandleAsync(context);

        Assert.True(result.Success);
        Assert.Equal("typed context", result.Message);
    }

    [CommandOwners("grp3")]
    [CommandDescriptor("cmd7", "Command 7", "Command 7 under grp3.", CommandTypes.Leaf)]
    private sealed class Cmd7Runner : IDeclarativeRunner
    {
        public Task<VectraResult> HandleAsync(
            VectraExecutionContext context,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(new VectraResult { Success = true });
    }

    private sealed record TestRunnerContext(string Value);

    private sealed record TestRunnerResult(string Value);

    private sealed class TestRunnerAdapter : ICommandRunnerAdapter<TestRunnerContext, TestRunnerResult>
    {
        public TestRunnerContext CreateContext(VectraExecutionContext context) => new("typed context");

        public VectraResult ToVectraResult(TestRunnerResult result) => new()
        {
            Success = true,
            Message = result.Value
        };
    }

    private sealed class AdapterRunner : CommandRunner<TestRunnerContext, TestRunnerResult>
    {
        public AdapterRunner(ICommandRunnerAdapter<TestRunnerContext, TestRunnerResult> adapter) : base(adapter)
        {
        }

        protected override Task<TestRunnerResult> RunAsync(
            TestRunnerContext context,
            CancellationToken cancellationToken) =>
            Task.FromResult(new TestRunnerResult(context.Value));
    }

    private static Assembly CreateRunnerAssemblyWithoutOwners()
    {
        var assembly = AssemblyBuilder.DefineDynamicAssembly(
            new AssemblyName("VectraRunnerWithoutOwners"),
            AssemblyBuilderAccess.Run);
        var module = assembly.DefineDynamicModule("Main");
        var type = module.DefineType(
            "RunnerWithoutOwners",
            TypeAttributes.Public | TypeAttributes.Class);
        type.AddInterfaceImplementation(typeof(IDeclarativeRunner));

        var descriptorConstructor = typeof(CommandDescriptorAttribute).GetConstructor(
            new[] { typeof(string), typeof(string), typeof(string), typeof(CommandTypes) })!;
        type.SetCustomAttribute(new CustomAttributeBuilder(
            descriptorConstructor,
            new object[] { "run", "Run", "Run command", CommandTypes.Leaf }));

        var handlerInterface = typeof(ICommandHandler);
        var handleMethod = handlerInterface.GetMethod(nameof(ICommandHandler.HandleAsync))!;
        var implementation = type.DefineMethod(
            handleMethod.Name,
            MethodAttributes.Public | MethodAttributes.Virtual | MethodAttributes.Final | MethodAttributes.NewSlot,
            handleMethod.ReturnType,
            handleMethod.GetParameters().Select(parameter => parameter.ParameterType).ToArray());
        var il = implementation.GetILGenerator();
        il.Emit(OpCodes.Ldstr, "Not invoked by descriptor discovery.");
        il.Emit(OpCodes.Newobj, typeof(NotImplementedException).GetConstructor(new[] { typeof(string) })!);
        il.Emit(OpCodes.Throw);
        type.DefineMethodOverride(implementation, handleMethod);

        type.CreateType();
        return assembly;
    }
}