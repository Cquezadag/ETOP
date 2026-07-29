CREATE SCHEMA IF NOT EXISTS recordings;

CREATE TABLE recordings."CallRecordings" (
    "Id" UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    "TenantId" UUID NOT NULL,
    "DeviceId" UUID NOT NULL,
    "PhoneNumber" VARCHAR(50) NOT NULL,
    "Direction" VARCHAR(20) NOT NULL DEFAULT 'Outbound',
    "StartedAt" TIMESTAMPTZ NOT NULL,
    "EndedAt" TIMESTAMPTZ,
    "DurationSeconds" INTEGER,
    "Status" VARCHAR(20) NOT NULL DEFAULT 'Recording',
    "AsteriskChannel" VARCHAR(200),
    "AsteriskUniqueId" VARCHAR(100),
    "RecordingPath" VARCHAR(500),
    "FileSizeBytes" BIGINT DEFAULT 0,
    "Format" VARCHAR(10) DEFAULT 'wav',
    "SampleRate" INTEGER DEFAULT 8000,
    "Notes" VARCHAR(500),
    "CreatedBy" VARCHAR(100),
    "CreatedAt" TIMESTAMPTZ DEFAULT NOW(),
    "LastModifiedBy" VARCHAR(100),
    "LastModifiedAt" TIMESTAMPTZ
);

CREATE INDEX idx_callrecordings_tenant_device ON recordings."CallRecordings" ("TenantId", "DeviceId");
CREATE INDEX idx_callrecordings_asterisk_id ON recordings."CallRecordings" ("AsteriskUniqueId");
