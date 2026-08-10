-- Add device identity fields to Devices table
ALTER TABLE "devices"."Devices" ADD COLUMN IF NOT EXISTS "PhoneImei" VARCHAR(20) NULL;
ALTER TABLE "devices"."Devices" ADD COLUMN IF NOT EXISTS "PhoneImsi" VARCHAR(20) NULL;
ALTER TABLE "devices"."Devices" ADD COLUMN IF NOT EXISTS "NetworkOperator" VARCHAR(50) NULL;
ALTER TABLE "devices"."Devices" ADD COLUMN IF NOT EXISTS "DeviceModel" VARCHAR(100) NULL;
ALTER TABLE "devices"."Devices" ADD COLUMN IF NOT EXISTS "DeviceManufacturer" VARCHAR(100) NULL;
