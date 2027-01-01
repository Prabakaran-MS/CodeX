namespace CoreX.Licentara.Abstractions;

using System;
using System.Threading;
using System.Threading.Tasks;
using CoreX.Licentara.Models;

public interface IEntitlementEvaluator
{
    bool IsGranted(License license, string entitlement);
}
