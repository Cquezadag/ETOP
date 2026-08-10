using ETOP.Domain.Devices.Entities;
using ETOP.Domain.Enums;
using ETOP.Domain.Incidents.Entities;

namespace ETOP.Application.Devices.DTOs;

public static class DeviceMappingExtensions
{
    public static DeviceDto ToDto(this Device device)
    {
        return new DeviceDto
        {
            Id = device.Id,
            TenantId = device.TenantId,
            DeviceName = device.DeviceName,
            SerialNumber = device.SerialNumber,
            Model = device.Model,
            FirmwareVersion = device.FirmwareVersion,
            Manufacturer = device.Manufacturer,
            Status = device.Status.ToString(),
            DeviceTypeId = device.DeviceTypeId,
            Description = device.Description,
            DeviceLocation = device.LocationName,
            AdapterId = device.AdapterId,
            LastSeenAt = device.LastSeenAt,
            CreatedAt = device.CreatedAt,
            Location = device.Location != null ? new GeoLocationDto
            {
                Latitude = device.Location.Latitude,
                Longitude = device.Location.Longitude,
                Altitude = device.Location.Altitude,
                Accuracy = device.Location.Accuracy
            } : null,
            PhoneImei = device.PhoneImei,
            PhoneImsi = device.PhoneImsi,
            NetworkOperator = device.NetworkOperator,
            DeviceModel = device.DeviceModel,
            DeviceManufacturer = device.DeviceManufacturer
        };
    }

    public static DeviceDetailDto ToDetailDto(this Device device)
    {
        var dto = new DeviceDetailDto
        {
            Id = device.Id,
            TenantId = device.TenantId,
            DeviceName = device.DeviceName,
            SerialNumber = device.SerialNumber,
            Model = device.Model,
            FirmwareVersion = device.FirmwareVersion,
            Manufacturer = device.Manufacturer,
            Status = device.Status.ToString(),
            DeviceTypeId = device.DeviceTypeId,
            Description = device.Description,
            DeviceLocation = device.LocationName,
            AdapterId = device.AdapterId,
            LastSeenAt = device.LastSeenAt,
            CreatedAt = device.CreatedAt,
            ConnectedAdapters = device.ConnectedAdapters.ToList(),
            PhoneImei = device.PhoneImei,
            PhoneImsi = device.PhoneImsi,
            NetworkOperator = device.NetworkOperator,
            DeviceModel = device.DeviceModel,
            DeviceManufacturer = device.DeviceManufacturer
        };

        if (device.Location != null)
        {
            dto.Location = new GeoLocationDto
            {
                Latitude = device.Location.Latitude,
                Longitude = device.Location.Longitude,
                Altitude = device.Location.Altitude,
                Accuracy = device.Location.Accuracy
            };
        }

        return dto;
    }

    public static TelemetryStreamDto ToDto(this TelemetryStream stream)
    {
        return new TelemetryStreamDto
        {
            Id = stream.Id,
            DeviceId = stream.DeviceId,
            StreamName = stream.StreamName,
            MetricName = stream.MetricName,
            Unit = stream.Unit,
            Value = stream.Value,
            Timestamp = stream.Timestamp,
            ValidationStatus = stream.ValidationStatus.ToString()
        };
    }

    public static CommandDto ToDto(this Command command)
    {
        return new CommandDto
        {
            Id = command.Id,
            TenantId = command.TenantId,
            DeviceId = command.DeviceId,
            CommandType = command.CommandType,
            Status = command.Status.ToString(),
            SentAt = command.SentAt,
            StartedAt = command.StartedAt,
            CompletedAt = command.CompletedAt,
            ResultOutput = command.ResultOutput,
            ErrorMessage = command.ErrorMessage,
            ErrorCode = command.ErrorCode,
            ExecutionTime = command.ExecutionTime
        };
    }

    public static IncidentDto ToDto(this Incident incident)
    {
        return new IncidentDto
        {
            Id = incident.Id,
            TenantId = incident.TenantId,
            DeviceId = incident.DeviceId,
            Title = incident.Title,
            Description = incident.Description,
            Severity = incident.Severity,
            Status = incident.Status.ToString(),
            CreatedAt = incident.CreatedAt,
            AcknowledgedAt = incident.AcknowledgedAt,
            ResolvedAt = incident.ResolvedAt
        };
    }
}
