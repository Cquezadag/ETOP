-- Add CreatedBy column to ScheduledCalls table
-- Stores the email of the user who created the schedule

ALTER TABLE scheduling."ScheduledCalls" ADD COLUMN IF NOT EXISTS "CreatedBy" VARCHAR(200) NULL;
