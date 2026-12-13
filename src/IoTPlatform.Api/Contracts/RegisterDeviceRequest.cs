using System.ComponentModel.DataAnnotations;
using IoTPlatform.Domain.Enums;

namespace IoTPlatform.Api.Contracts;

/// <summary>
/// Body of <c>POST /api/devices</c>. Every field is required (the attributes sit on the constructor parameters, as ASP.NET Core demands for records): value types are nullable so that a missing
/// field is a 400 from <c>[ApiController]</c> instead of silently becoming 0 or a default date.
/// Format rules (serial pattern, lengths, operating range, date not in the future) stay in the domain.
/// </summary>
public sealed record RegisterDeviceRequest(
    [Required] string SerialNumber,
    [Required] string Name,
    [Required] DeviceType? DeviceType,
    [Required] string Location,
    [Required] decimal? OperatingMin,
    [Required] decimal? OperatingMax,
    [Required] string OperatingUnit,
    [Required] DateTime? InstalledOnUtc);