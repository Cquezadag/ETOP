-- Add CallerInfo column to Commands table
-- Stores the email of the user who initiated the call

ALTER TABLE devices."Commands" ADD COLUMN IF NOT EXISTS "CallerInfo" VARCHAR(200) NULL;
