namespace CoreX.AegisExample.Authorization;

using System;
using System.Collections.Concurrent;
using System.Threading;
using System.Threading.Tasks;
using CoreX.Aegis.Authorization;
using CoreX.Aegis.Contracts.Abstractions;

/// <summary>In-memory policy registry for the sample application.</summary>
internal sealed class SampleAuthorizationPolicyProvider : IAuthorizationPolicyProvider
{
    private readonly ConcurrentDictionary<string, AuthorizationPolicy> _policies =
        new ConcurrentDictionary<string, AuthorizationPolicy>(StringComparer.Ordinal);

    public SampleAuthorizationPolicyProvider()
    {
        RegisterPolicy(new AuthorizationPolicy(
            "DeviceExecution",
            new IAuthorizationRequirement[] { new PermissionRequirement("device.execute") }));
        RegisterPolicy(new AuthorizationPolicy(
            "DeviceRead",
            new IAuthorizationRequirement[] { new PermissionRequirement("device.read") }));
        RegisterPolicy(new AuthorizationPolicy(
            "UserManagement",
            new IAuthorizationRequirement[] { new PermissionRequirement("user.manage") }));
        RegisterPolicy(new AuthorizationPolicy(
            "AuditRead",
            new IAuthorizationRequirement[] { new PermissionRequirement("audit.read") }));
        RegisterPolicy(new AuthorizationPolicy(
            "SystemConfiguration",
            new IAuthorizationRequirement[] { new PermissionRequirement("system.configure") }));
    }

    public void RegisterPolicy(AuthorizationPolicy policy)
    {
        if (!_policies.TryAdd(policy.Name, policy))
        {
            throw new InvalidOperationException("A policy with the same name is already registered.");
        }
    }

    public Task<AuthorizationPolicy?> GetPolicyAsync(
        string policyName,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _policies.TryGetValue(policyName, out AuthorizationPolicy? policy);
        return Task.FromResult(policy);
    }
}
