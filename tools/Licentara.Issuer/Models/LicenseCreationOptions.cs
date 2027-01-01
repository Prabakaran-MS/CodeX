namespace CoreX.Licentara.Issuer;

using System;
using System.Collections.Generic;
using System.IdentityModel.Tokens.Jwt;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using CoreX.Licentara.Models;
using Microsoft.IdentityModel.Tokens;

public sealed record LicenseCreationOptions(Guid Id, string Issuer, string Audience, string Organization, string ProductId,
    string Plan, DateTimeOffset NotBefore, DateTimeOffset ExpiresAt, IReadOnlyList<string> Entitlements,
    long MaxUsers, long MaxDevices, string KeyId);
