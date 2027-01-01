namespace CoreX.Licentara.Exceptions;

using System;

public sealed class LicenseException : Exception
{
    public LicenseException(string message) : base(message) { }
    public LicenseException(string message, Exception innerException) : base(message, innerException) { }
}
