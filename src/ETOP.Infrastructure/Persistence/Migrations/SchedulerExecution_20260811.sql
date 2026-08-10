-- Migration: Add ScheduledCallExecution table and ScheduledCall extensions
-- Date: 2026-08-11

CREATE TABLE IF NOT EXISTS scheduling."ScheduledCallExecutions" (
    "Id" UUID PRIMARY KEY,
    "TenantId" UUID NOT NULL,
    "DeviceId" UUID NOT NULL,
    "ScheduledCallId" UUID NOT NULL,
    "PhoneNumber" VARCHAR(50) NOT NULL,
    "ScheduledAt" TIMESTAMP NOT NULL,
    "StartedAt" TIMESTAMP NOT NULL,
    "CompletedAt" TIMESTAMP NULL,
    "DurationSeconds" INTEGER NULL,
    "Status" VARCHAR(20) NOT NULL DEFAULT 'Pending',
    "AsteriskChannel" VARCHAR(200) NULL,
    "RecordingId" UUID NULL,
    "ErrorMessage" TEXT NULL,
    "ErrorCode" VARCHAR(50) NULL,
    "CreatedAt" TIMESTAMP NOT NULL DEFAULT NOW(),
    "CreatedBy" UUID NULL,
    "LastModifiedAt" TIMESTAMP NULL,
    "LastModifiedBy" UUID NULL
);

CREATE INDEX IF NOT EXISTS idx_executions_schedule ON scheduling."ScheduledCallExecutions" ("ScheduledCallId");
CREATE INDEX IF NOT EXISTS idx_executions_device ON scheduling."ScheduledCallExecutions" ("DeviceId");
CREATE INDEX IF NOT EXISTS idx_executions_status ON scheduling."ScheduledCallExecutions" ("Status", "ScheduledAt");

-- Add new columns to ScheduledCalls
ALTER TABLE scheduling."ScheduledCalls" ADD COLUMN IF NOT EXISTS "LastExecutionAt" TIMESTAMP NULL;
ALTER TABLE scheduling."ScheduledCalls" ADD COLUMN IF NOT EXISTS "FailedCalls" INTEGER NOT NULL DEFAULT 0;
