-- Sprint 14: Tenant-Configurable Rules & Notifications
-- Migration: Add AlertRules, NotificationPreferences tables, TenantId indexes, composite indexes

BEGIN;

-- Create AlertRules table
CREATE TABLE IF NOT EXISTS rules."AlertRules" (
    "Id" UUID NOT NULL DEFAULT gen_random_uuid(),
    "TenantId" UUID,
    "RuleId" CHARACTER VARYING(100) NOT NULL,
    "Name" CHARACTER VARYING(200) NOT NULL,
    "Description" CHARACTER VARYING(2000),
    "StreamName" CHARACTER VARYING(100) NOT NULL,
    "MetricName" CHARACTER VARYING(100) NOT NULL,
    "Operator" CHARACTER VARYING(50) NOT NULL,
    "Threshold" DOUBLE PRECISION NOT NULL,
    "Duration" INTERVAL,
    "Severity" CHARACTER VARYING(50) NOT NULL,
    "DeviceType" CHARACTER VARYING(100),
    "IsActive" BOOLEAN NOT NULL DEFAULT TRUE,
    "IsDefault" BOOLEAN NOT NULL DEFAULT FALSE,
    "CreatedAt" TIMESTAMP WITH TIME ZONE NOT NULL DEFAULT (NOW() AT TIME ZONE 'UTC'),
    "UpdatedAt" TIMESTAMP WITH TIME ZONE,
    CONSTRAINT "PK_AlertRules" PRIMARY KEY ("Id")
);

CREATE INDEX IF NOT EXISTS "IX_AlertRules_TenantId" ON rules."AlertRules" ("TenantId");
CREATE INDEX IF NOT EXISTS "IX_AlertRules_RuleId" ON rules."AlertRules" ("RuleId");
CREATE INDEX IF NOT EXISTS "IX_AlertRules_TenantId_RuleId" ON rules."AlertRules" ("TenantId", "RuleId");
CREATE INDEX IF NOT EXISTS "IX_AlertRules_IsDefault_IsActive" ON rules."AlertRules" ("IsDefault", "IsActive");

-- Create NotificationPreferences table
CREATE TABLE IF NOT EXISTS notifications."NotificationPreferences" (
    "Id" UUID NOT NULL DEFAULT gen_random_uuid(),
    "TenantId" UUID NOT NULL,
    "RuleId" CHARACTER VARYING(100),
    "Channel" CHARACTER VARYING(50) NOT NULL,
    "Recipient" CHARACTER VARYING(500) NOT NULL,
    "IsEnabled" BOOLEAN NOT NULL DEFAULT TRUE,
    "SeverityFilter" CHARACTER VARYING(200),
    "CreatedAt" TIMESTAMP WITH TIME ZONE NOT NULL DEFAULT (NOW() AT TIME ZONE 'UTC'),
    "UpdatedAt" TIMESTAMP WITH TIME ZONE,
    CONSTRAINT "PK_NotificationPreferences" PRIMARY KEY ("Id")
);

CREATE INDEX IF NOT EXISTS "IX_NotificationPreferences_TenantId" ON notifications."NotificationPreferences" ("TenantId");
CREATE INDEX IF NOT EXISTS "IX_NotificationPreferences_TenantId_RuleId" ON notifications."NotificationPreferences" ("TenantId", "RuleId");

-- Add TenantId indexes to existing tables
CREATE INDEX IF NOT EXISTS "IX_Devices_TenantId" ON devices."Devices" ("TenantId");
CREATE INDEX IF NOT EXISTS "IX_Commands_TenantId" ON devices."Commands" ("TenantId");

-- Add composite index to Incidents table
CREATE INDEX IF NOT EXISTS "IX_Incidents_TenantId_Status_CreatedAt" ON ops."Incidents" ("TenantId", "Status", "CreatedAt");

-- Seed default AlertRules (10 rules)
INSERT INTO rules."AlertRules" ("RuleId", "Name", "Description", "StreamName", "MetricName", "Operator", "Threshold", "Severity", "IsDefault", "IsActive")
VALUES
    ('LOW_RSSI', 'Low Signal Strength', 'RSSI below acceptable threshold', 'signal-quality', 'rssi', 'LessThan', 10, 'High', TRUE, TRUE),
    ('CRITICAL_RSSI', 'Critical Signal Strength', 'RSSI critically low', 'signal-quality', 'rssi', 'LessThan', 5, 'Critical', TRUE, TRUE),
    ('SIGNAL_DEGRADED', 'Signal Degraded', 'RSSI degraded from normal levels', 'signal-quality', 'rssi', 'LessThan', 15, 'Medium', TRUE, TRUE),
    ('HIGH_CPU', 'High CPU Usage', 'CPU usage exceeds threshold', 'device-metrics', 'cpu-usage', 'GreaterThan', 90, 'Medium', TRUE, TRUE),
    ('HIGH_MEMORY', 'High Memory Usage', 'Memory usage exceeds threshold', 'device-metrics', 'memory-usage', 'GreaterThan', 85, 'Medium', TRUE, TRUE),
    ('BATTERY_LOW', 'Battery Low', 'Battery level critically low', 'device-metrics', 'battery', 'LessThan', 20, 'High', TRUE, TRUE),
    ('BATTERY_CRITICAL', 'Battery Critical', 'Battery about to die', 'device-metrics', 'battery', 'LessThan', 10, 'Critical', TRUE, TRUE),
    ('TEMPERATURE_HIGH', 'Temperature High', 'Device temperature exceeds safe range', 'device-metrics', 'temperature', 'GreaterThan', 60, 'High', TRUE, TRUE),
    ('TEMPERATURE_CRITICAL', 'Temperature Critical', 'Device temperature critically high', 'device-metrics', 'temperature', 'GreaterThan', 80, 'Critical', TRUE, TRUE),
    ('GPS_LOST', 'GPS Signal Lost', 'GPS accuracy degraded beyond threshold', 'device-metrics', 'gps-accuracy', 'GreaterThan', 100, 'Medium', TRUE, TRUE)
ON CONFLICT DO NOTHING;

-- Seed default NotificationPreference (Console to admin for all tenants)
-- This is a placeholder; real notification routing will be implemented in Sprint 15

COMMIT;
