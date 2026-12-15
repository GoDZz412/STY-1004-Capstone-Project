using System.ComponentModel.DataAnnotations;
using IoTPlatform.Domain.Enums;

namespace IoTPlatform.Api.Contracts;

/// <summary>
/// Body of <c>POST /api/devices/{id}/status</c>. Nullable + <c>[Required]</c> so a missing status is a 400.
/// An unknown status string is rejected by the enum converter (also a 400).
/// </summary>
public sealed record ChangeStatusRequest([Required] DeviceStatus? Status);