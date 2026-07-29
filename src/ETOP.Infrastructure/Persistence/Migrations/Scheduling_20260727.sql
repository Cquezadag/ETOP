CREATE SCHEMA IF NOT EXISTS scheduling;

CREATE TABLE scheduling."ScheduledCalls" (
    "Id" UUID PRIMARY KEY,
    "TenantId" UUID NOT NULL,
    "DeviceId" UUID NOT NULL,
    "PhoneNumber" VARCHAR(50) NOT NULL,
    "Name" VARCHAR(200) NOT NULL,
    "IsEnabled" BOOLEAN NOT NULL DEFAULT FALSE,
    "StartDate" TIMESTAMP NOT NULL,
    "EndDate" TIMESTAMP NOT NULL,
    "CallDurationSeconds" INTEGER NOT NULL DEFAULT 300,
    "RestDurationSeconds" INTEGER NOT NULL DEFAULT 300,
    "ActiveDays" VARCHAR(200) NOT NULL DEFAULT 'Mon,Tue,Wed,Thu,Fri,Sat,Sun',
    "DayStartTime" VARCHAR(10) NULL,
    "DayEndTime" VARCHAR(10) NULL,
    "LastCallAt" TIMESTAMP NULL,
    "NextCallAt" TIMESTAMP NULL,
    "TotalCalls" INTEGER NOT NULL DEFAULT 0,
    "TotalCallMinutes" INTEGER NOT NULL DEFAULT 0,
    "CreatedAt" TIMESTAMP NOT NULL DEFAULT NOW(),
    "CreatedBy" UUID NULL,
    "LastModifiedAt" TIMESTAMP NULL,
    "LastModifiedBy" UUID NULL
);

CREATE INDEX idx_scheduledcalls_tenant ON scheduling."ScheduledCalls" ("TenantId");
CREATE INDEX idx_scheduledcalls_enabled ON scheduling."ScheduledCalls" ("IsEnabled", "NextCallAt");
CREATE INDEX idx_scheduledcalls_tenant_enabled ON scheduling."ScheduledCalls" ("TenantId", "IsEnabled");
