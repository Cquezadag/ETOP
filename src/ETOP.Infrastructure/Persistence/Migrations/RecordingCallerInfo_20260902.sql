-- Add CallerInfo column to CallRecordings table
-- Stores the email of the user who initiated the call

ALTER TABLE recordings."CallRecordings" ADD COLUMN IF NOT EXISTS "CallerInfo" VARCHAR(200) NULL;
