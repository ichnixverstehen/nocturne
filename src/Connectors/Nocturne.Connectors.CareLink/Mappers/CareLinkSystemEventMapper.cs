using Nocturne.Connectors.CareLink.Models;
using Nocturne.Connectors.CareLink.Utilities;
using Nocturne.Core.Constants;
using Nocturne.Core.Models;

namespace Nocturne.Connectors.CareLink.Mappers;

public static class CareLinkSystemEventMapper
{
    public static SystemEvent? Map(CareLinkAlarm? alarm, double pumpOffsetMs, long serverTimeMs)
    {
        if (alarm == null || string.IsNullOrEmpty(alarm.Datetime))
            return null;

        var timestamp = CareLinkTimestampParser.ParseSgTimestamp(alarm.Datetime, pumpOffsetMs);
        if (timestamp == null)
            return null;

        var mills = new DateTimeOffset(timestamp.Value, TimeSpan.Zero).ToUnixTimeMilliseconds();

        var metadata = new Dictionary<string, object>
        {
            ["flash"] = alarm.Flash,
        };

        // Add all properties from CareLinkAlarm to metadata for detailed hover information
        if (!string.IsNullOrEmpty(alarm.Type))
            metadata["type"] = alarm.Type;
        if (alarm.Version.HasValue)
            metadata["version"] = alarm.Version.Value;
        if (!string.IsNullOrEmpty(alarm.Datetime))
            metadata["datetime"] = alarm.Datetime;
        if (!string.IsNullOrEmpty(alarm.Kind))
            metadata["kind"] = alarm.Kind;
        if (alarm.Code != 0) // Only add code if it's not default
            metadata["code"] = alarm.Code;

        return new SystemEvent
        {
            Id = Guid.CreateVersion7().ToString(),
            EventType = SystemEventType.Alarm,
            Category = SystemEventCategory.Pump,
            Code = alarm.Code.ToString(),
            Description = alarm.Type,
            Mills = mills,
            Source = DataSources.CareLinkConnector,
            OriginalId = $"carelink_alarm_{alarm.Code}_{mills}",
            CreatedAt = DateTime.UtcNow,
            Metadata = metadata.Count > 0 ? metadata : null,
        };
    }

    /// <summary>
    /// Maps the periodic payload's notification history (active + cleared) to <see cref="SystemEvent"/>
    /// records. Deduped by <c>referenceGUID</c> so the every-5-min refetch upserts rather than
    /// duplicates. Notifications without a stable <c>referenceGUID</c> are skipped (no reliable key).
    /// </summary>
    public static List<SystemEvent> MapNotifications(
        CareLinkNotificationHistory? history, double pumpOffsetMs)
    {
        if (history == null)
            return [];

        var results = new List<SystemEvent>();
        var seen = new HashSet<string>(StringComparer.Ordinal);

        foreach (var notification in (history.ActiveNotifications ?? []).Concat(history.ClearedNotifications ?? []))
        {
            var systemEvent = MapNotification(notification, pumpOffsetMs);
            if (systemEvent?.OriginalId != null && seen.Add(systemEvent.OriginalId))
                results.Add(systemEvent);
        }

        return results;
    }

    private static SystemEvent? MapNotification(CareLinkNotification notification, double pumpOffsetMs)
    {
        if (string.IsNullOrEmpty(notification.ReferenceGUID))
            return null;

        var timestamp = CareLinkTimestampParser.ParseSgTimestamp(
            notification.TriggeredDateTime ?? notification.DateTime, pumpOffsetMs);
        if (timestamp == null)
            return null;

        var mills = new DateTimeOffset(timestamp.Value, TimeSpan.Zero).ToUnixTimeMilliseconds();

        var metadata = new Dictionary<string, object>();
        if (notification.UnitsRemaining.HasValue)
            metadata["unitsRemaining"] = notification.UnitsRemaining.Value;
            
        // Add all properties from CareLinkNotification to metadata for detailed hover information
        if (!string.IsNullOrEmpty(notification.ReferenceGUID))
            metadata["referenceGUID"] = notification.ReferenceGUID;
        if (!string.IsNullOrEmpty(notification.DateTime))
            metadata["dateTime"] = notification.DateTime;
        if (!string.IsNullOrEmpty(notification.TriggeredDateTime))
            metadata["triggeredDateTime"] = notification.TriggeredDateTime;
        if (!string.IsNullOrEmpty(notification.Type))
            metadata["type"] = notification.Type;
        if (notification.FaultId.HasValue)
            metadata["faultId"] = notification.FaultId.Value;
        if (!string.IsNullOrEmpty(notification.MessageId))
            metadata["messageId"] = notification.MessageId;

        return new SystemEvent
        {
            Id = Guid.CreateVersion7().ToString(),
            EventType = string.Equals(notification.Type, "ALERT", StringComparison.OrdinalIgnoreCase)
                ? SystemEventType.Alarm
                : SystemEventType.Info,
            Category = SystemEventCategory.Pump,
            Code = notification.FaultId?.ToString(),
            Description = notification.MessageId,
            Mills = mills,
            Source = DataSources.CareLinkConnector,
            OriginalId = $"carelink_notification_{notification.ReferenceGUID}",
            CreatedAt = DateTime.UtcNow,
            Metadata = metadata.Count > 0 ? metadata : null,
        };
    }
}
