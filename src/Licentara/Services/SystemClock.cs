namespace CoreX.Licentara.Services;

using System;
using System.Threading;
using System.Threading.Tasks;
using CoreX.Licentara.Abstractions;
using CoreX.Licentara.Models;

public sealed class SystemClock : ILicenseClock
{
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
}
