namespace CoreX.Licentara.Abstractions;

using System;
using System.Threading;
using System.Threading.Tasks;
using CoreX.Licentara.Models;

public interface ILicenseSignatureVerifier
{
    LicenseValidationResult Verify(string token);
}
