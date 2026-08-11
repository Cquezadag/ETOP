CREATE TABLE IF NOT EXISTS devices."PollingConfig" (
    "Id" UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    "TenantId" UUID NOT NULL,
    "IdlePollSeconds" INTEGER NOT NULL DEFAULT 900,
    "ActiveCallPollSeconds" INTEGER NOT NULL DEFAULT 5,
    "CsqIdleSeconds" INTEGER NOT NULL DEFAULT 900,
    "CsqActiveSeconds" INTEGER NOT NULL DEFAULT 5,
    "CregSeconds" INTEGER NOT NULL DEFAULT 1800,
    "CpinSeconds" INTEGER NOT NULL DEFAULT 3600,
    "DeviceInfoSeconds" INTEGER NOT NULL DEFAULT 3600,
    "CreatedAt" TIMESTAMP NOT NULL DEFAULT NOW()
);

CREATE INDEX IF NOT EXISTS idx_pollingconfig_tenant ON devices."PollingConfig" ("TenantId");
