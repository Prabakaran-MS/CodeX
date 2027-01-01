namespace CoreX.Licentara.Abstractions;

using System;
using System.Threading;
using System.Threading.Tasks;
using CoreX.Licentara.Models;

public interface IQuotaEvaluator
{
    QuotaDecision Evaluate(License license, string quota, long current, long requested);
}
