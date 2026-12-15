namespace IoTPlatform.Web.Api;

/// <summary>One status button on the device page.</summary>
public sealed record StatusAction(DeviceStatus Target, string Label, bool IsDestructive);

/// <summary>
/// Which status buttons to offer for each status. This mirrors DeviceAsset.AllowedTransitions in the Domain
/// (the Web project cannot reference it). The API stays the authority: a transition this table wrongly offers
/// is still refused with a 409, which the device page shows.
/// </summary>
public static class DeviceStatusRules
{
    private static readonly StatusAction Decommission = new(DeviceStatus.Decommissioned, "Decommission", true);

    private static readonly IReadOnlyDictionary<DeviceStatus, StatusAction[]> Actions =
        new Dictionary<DeviceStatus, StatusAction[]>
        {
            [DeviceStatus.Provisioned] = [new(DeviceStatus.Active, "Activate", false), Decommission],
            [DeviceStatus.Active] = [new(DeviceStatus.UnderMaintenance, "Start maintenance", false), Decommission],
            [DeviceStatus.UnderMaintenance] = [new(DeviceStatus.Active, "Complete maintenance", false), Decommission],
            [DeviceStatus.Decommissioned] = [],
        };

    public static IReadOnlyList<StatusAction> ActionsFor(DeviceStatus status) =>
        Actions.TryGetValue(status, out var actions) ? actions : [];

    public static string Label(DeviceStatus status) => status switch
    {
        DeviceStatus.UnderMaintenance => "Under maintenance",
        _ => status.ToString(),
    };
}