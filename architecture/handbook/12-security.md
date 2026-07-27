# Chapter 12 — Security

## 12.1 Security Architecture Overview

```
┌─────────────────────────────────────────────────────────────────┐
│                        CLIENT LAYER                               │
│  ┌──────────┐  ┌──────────┐  ┌──────────┐  ┌──────────────┐   │
│  │ Web App  │  │ Mobile   │  │ API      │  │ Device       │   │
│  │ (SPA)    │  │ App      │  │ Consumer │  │ (MQTT)       │   │
│  └────┬─────┘  └────┬─────┘  └────┬─────┘  └──────┬───────┘   │
└───────┼──────────────┼──────────────┼───────────────┼───────────┘
        │              │              │               │
        ▼              ▼              ▼               ▼
┌─────────────────────────────────────────────────────────────────┐
│                     API GATEWAY / INGRESS                         │
│  • TLS Termination (TLS 1.3)                                    │
│  • Rate Limiting                                                │
│  • WAF Rules                                                    │
│  • Bot Detection                                                │
└──────────────────────────────────┬──────────────────────────────┘
                                   │
        ┌──────────────────────────┼──────────────────────────┐
        │                          │                          │
        ▼                          ▼                          ▼
┌──────────────┐          ┌──────────────┐          ┌──────────────┐
│    IAM       │          │   OAuth2     │          │   LDAP/AD    │
│   Service    │          │   Provider   │          │   Federation │
└──────┬───────┘          └──────┬───────┘          └──────┬───────┘
       │                         │                         │
       └─────────────────────────┼─────────────────────────┘
                                 │
                                 ▼
┌─────────────────────────────────────────────────────────────────┐
│                   AUTHORIZATION LAYER                             │
│  ┌──────────┐  ┌──────────┐  ┌──────────┐  ┌──────────────┐   │
│  │   RBAC   │  │   ABAC   │  │   ACL    │  │   Policy     │   │
│  │  Engine  │  │  Engine  │  │  Check   │  │   Decision   │   │
│  └──────────┘  └──────────┘  └──────────┘  └──────────────┘   │
└─────────────────────────────────────────────────────────────────┘
```

## 12.2 Authentication

### JWT Bearer Tokens

```json
{
  "sub": "user-123",
  "email": "admin@etop.io",
  "name": "John Doe",
  "tenant_id": "tenant-456",
  "org_id": "org-789",
  "roles": ["admin", "operator"],
  "permissions": ["device:read", "device:write", "alarm:ack"],
  "iat": 1689273600,
  "exp": 1689277200,
  "iss": "https://auth.etop.io",
  "aud": "https://api.etop.io"
}
```

### Token Lifecycle

| Aspect | Value |
|--------|-------|
| Access token lifetime | 15 minutes |
| Refresh token lifetime | 7 days |
| Refresh token rotation | On every use |
| Token revocation | Immediate (Redis blacklist) |
| Offline access | Refresh token with `offline_access` scope |

### MFA (Multi-Factor Authentication)

| Method | Implementation | Priority |
|--------|---------------|----------|
| **TOTP** | RFC 6238 (Google Authenticator compatible) | P0 |
| **WebAuthn/Passkeys** | FIDO2 compliant | P0 |
| **SMS** | Via provider API (backup only) | P1 |
| **Email** | OTP via email (backup only) | P1 |

### Passkeys (WebAuthn)

```json
{
  "rp": {
    "name": "ETOP Platform",
    "id": "etop.io"
  },
  "user": {
    "id": "user-123",
    "name": "admin@etop.io",
    "displayName": "John Doe"
  },
  "pubKeyCredParams": [
    { "type": "public-key", "alg": -7 },   // ES256
    { "type": "public-key", "alg": -257 }  // RS256
  ],
  "authenticatorSelection": {
    "authenticatorAttachment": "platform",
    "userVerification": "required"
  }
}
```

### LDAP/Active Directory Federation

```
┌──────────┐     ┌──────────┐     ┌──────────┐
│  ETOP    │────►│  LDAP    │────►│ Active   │
│  IAM     │     │  Server  │     │ Directory│
└──────────┘     └──────────┘     └──────────┘

Sync Strategy:
• User attributes synced on login (lazy sync)
• Group membership synced hourly (scheduled)
• Full sync weekly (background job)
• Conflict resolution: ETOP wins for local attributes
```

## 12.3 Authorization

### RBAC (Role-Based Access Control)

```json
{
  "roles": {
    "platform_admin": {
      "description": "Full platform access",
      "permissions": ["*"]
    },
    "org_admin": {
      "description": "Organization administrator",
      "permissions": [
        "org:read", "org:update",
        "tenant:*", "user:*",
        "device:*", "alarm:*",
        "command:*", "workflow:*",
        "report:*", "config:*"
      ]
    },
    "operator": {
      "description": "NOC operator",
      "permissions": [
        "device:read", "device:list",
        "alarm:read", "alarm:ack", "alarm:resolve",
        "command:execute", "command:read",
        "telemetry:read",
        "incident:read", "incident:update"
      ]
    },
    "viewer": {
      "description": "Read-only access",
      "permissions": [
        "device:read", "device:list",
        "alarm:read",
        "telemetry:read",
        "report:read"
      ]
    },
    "field_technician": {
      "description": "Field operations",
      "permissions": [
        "device:read", "device:update",
        "command:execute",
        "alarm:read", "alarm:ack",
        "telemetry:read"
      ]
    }
  }
}
```

### ABAC (Attribute-Based Access Control)

```json
{
  "policies": [
    {
      "id": "tenant-isolation",
      "description": "Users can only access resources in their tenant",
      "effect": "permit",
      "action": "*",
      "resource": "*",
      "condition": {
        "type": "stringEquals",
        "attribute": "resource.tenantId",
        "value": "context.tenantId"
      }
    },
    {
      "id": "device-read-same-org",
      "description": "Users can only read devices in their organization",
      "effect": "permit",
      "action": "read",
      "resource": "device",
      "condition": {
        "type": "and",
        "conditions": [
          {
            "type": "stringEquals",
            "attribute": "resource.orgId",
            "value": "context.orgId"
          },
          {
            "type": "stringIn",
            "attribute": "context.roles",
            "value": ["admin", "operator", "viewer"]
          }
        ]
      }
    },
    {
      "id": "critical-alarm-approval",
      "description": "Critical alarms require admin approval to resolve",
      "effect": "deny",
      "action": "resolve",
      "resource": "alarm",
      "condition": {
        "type": "and",
        "conditions": [
          {
            "type": "stringEquals",
            "attribute": "resource.severity",
            "value": "critical"
          },
          {
            "type": "stringNotIn",
            "attribute": "context.roles",
            "value": ["admin", "platform_admin"]
          }
        ]
      }
    }
  ]
}
```

### Permission Hierarchy

```
platform_admin (wildcard)
├── org_admin
│   ├── tenant_admin
│   │   ├── operator
│   │   │   ├── viewer
│   │   │   └── field_technician
│   │   └── billing_manager
│   └── user_manager
└── security_admin
```

## 12.4 OAuth2 / OIDC

### Supported Flows

| Flow | Use Case |
|------|----------|
| Authorization Code + PKCE | Web SPA, Mobile App |
| Client Credentials | Service-to-service |
| Device Authorization | IoT devices, CLI tools |
| Refresh Token | Token renewal |

### Scopes

| Scope | Description |
|-------|-------------|
| `openid` | OIDC basic scope |
| `profile` | User profile information |
| `email` | User email address |
| `offline_access` | Refresh token issuance |
| `device:read` | Read device data |
| `device:write` | Modify device data |
| `alarm:read` | Read alarms |
| `alarm:write` | Modify alarms |
| `command:execute` | Execute commands |
| `telemetry:read` | Read telemetry |
| `admin:*` | Administrative operations |

### OIDC Discovery

```json
{
  "issuer": "https://auth.etop.io",
  "authorization_endpoint": "https://auth.etop.io/authorize",
  "token_endpoint": "https://auth.etop.io/token",
  "userinfo_endpoint": "https://auth.etop.io/userinfo",
  "jwks_uri": "https://auth.etop.io/.well-known/jwks.json",
  "registration_endpoint": "https://auth.etop.io/register",
  "scopes_supported": ["openid", "profile", "email", "offline_access"],
  "response_types_supported": ["code"],
  "grant_types_supported": ["authorization_code", "refresh_token", "client_credentials"],
  "subject_types_supported": ["public"],
  "id_token_signing_alg_values_supported": ["RS256", "ES256"],
  "token_endpoint_auth_methods_supported": ["client_secret_basic", "client_secret_post", "private_key_jwt"],
  "code_challenge_methods_supported": ["S256"]
}
```

## 12.5 API Keys

```json
{
  "keyId": "key-001",
  "name": "Production Integration",
  "prefix": "etop_live_",
  "scopes": ["device:read", "telemetry:read"],
  "expiresAt": "2027-07-13T00:00:00Z",
  "rateLimit": 500,
  "ipWhitelist": ["203.0.113.0/24"],
  "createdAt": "2026-07-13T00:00:00Z",
  "lastUsedAt": "2026-07-13T10:30:00Z"
}
```

### API Key Security

- Keys are hashed (SHA-256) before storage; original shown only once at creation
- Keys have configurable expiration (max 2 years)
- Keys can be scoped to specific endpoints
- Keys can be IP-restricted
- Key rotation supported (overlap period for zero-downtime rotation)
- Usage logging for every API key call

## 12.6 Secrets Management

```
┌──────────┐     ┌──────────┐     ┌──────────┐
│  ETOP    │────►│  HashiCorp│────►│  Cloud   │
│  Service │     │  Vault    │     │  KMS     │
└──────────┘     └──────────┘     └──────────┘
```

### Secrets Categories

| Category | Storage | Rotation |
|----------|---------|----------|
| Database passwords | Vault | Automatic (90 days) |
| API keys (external) | Vault | Manual |
| JWT signing keys | Vault | Automatic (365 days) |
| TLS certificates | Vault / Let's Encrypt | Automatic (90 days) |
| Encryption keys (at rest) | KMS | Annual |
| Webhook secrets | Vault | Manual |
| OAuth client secrets | Vault | Manual |

### Encryption at Rest

| Data Type | Algorithm | Key Size |
|-----------|-----------|----------|
| Database (PostgreSQL) | AES-256 | 256-bit |
| Object Storage (MinIO) | AES-256 | 256-bit |
| Cache (Redis) | TLS | — |
| Backups | AES-256 | 256-bit |
| Logs | AES-256 | 256-bit |

## 12.7 Audit Logging

Every mutation is logged with:

```json
{
  "auditId": "audit-001",
  "timestamp": "2026-07-13T10:30:00Z",
  "actor": {
    "type": "user",
    "id": "user-123",
    "email": "admin@etop.io",
    "ip": "203.0.113.50",
    "userAgent": "Mozilla/5.0..."
  },
  "action": "device.update",
  "resource": {
    "type": "device",
    "id": "device-456",
    "tenantId": "tenant-789"
  },
  "changes": {
    "name": { "old": "ISAT-001", "new": "Site-A-ISAT-001" },
    "status": { "old": "online", "new": "maintenance" }
  },
  "result": "success",
  "correlationId": "corr-abc-123"
}
```

### Audit Log Retention

| Data Type | Hot (DB) | Warm (S3) | Cold (Glacier) |
|-----------|----------|-----------|----------------|
| Authentication events | 90 days | 1 year | 7 years |
| Authorization events | 90 days | 1 year | 7 years |
| Data mutations | 90 days | 1 year | 3 years |
| API access logs | 30 days | 6 months | 1 year |
| Device commands | 90 days | 2 years | 7 years |

## 12.8 Network Security

### Zero Trust Model

```
┌─────────────────────────────────────────────────────────────────┐
│                     ZERO TRUST BOUNDARIES                         │
│                                                                   │
│  ┌─────────┐    ┌─────────┐    ┌─────────┐    ┌─────────┐     │
│  │  Client │───►│  API    │───►│ Service │───►│ Data    │     │
│  │  AuthZ  │    │  AuthZ  │    │  AuthZ  │    │  AuthZ  │     │
│  └─────────┘    └─────────┘    └─────────┘    └─────────┘     │
│                                                                   │
│  Every hop requires authentication and authorization             │
└─────────────────────────────────────────────────────────────────┘
```

### mTLS (Service-to-Service)

```yaml
# Kubernetes mTLS configuration
apiVersion: security.istio.io/v1
kind: PeerAuthentication
metadata:
  name: default
  namespace: etop
spec:
  mtls:
    mode: STRICT
```

### Network Policies

```yaml
# Kubernetes NetworkPolicy
apiVersion: networking.k8s.io/v1
kind: NetworkPolicy
metadata:
  name: api-server-policy
  namespace: etop
spec:
  podSelector:
    matchLabels:
      app: api-server
  policyTypes:
    - Ingress
    - Egress
  ingress:
    - from:
        - namespaceSelector:
            matchLabels:
              name: ingress-nginx
      ports:
        - port: 8080
  egress:
    - to:
        - podSelector:
            matchLabels:
              app: postgresql
      ports:
        - port: 5432
    - to:
        - podSelector:
            matchLabels:
              app: redis
      ports:
        - port: 6379
```

## 12.9 Security Scanning

| Tool | Purpose | Frequency |
|------|---------|-----------|
| **SonarQube** | Static analysis (SAST) | Every PR |
| **Snyk** | Dependency vulnerability scanning | Every PR + daily |
| **Trivy** | Container image scanning | Every build |
| **OWASP ZAP** | Dynamic analysis (DAST) | Weekly |
| **Nuclei** | Infrastructure scanning | Weekly |
| **Vault Scan** | Secrets detection in code | Every PR |

### Security Gates

| Gate | Condition | Action |
|------|-----------|--------|
| SAST | No critical/high vulnerabilities | Block merge |
| SCA | No known critical CVEs | Block merge |
| Container | No critical vulnerabilities | Block deployment |
| DAST | No high/medium findings | Block release |
| Secrets | No detected secrets | Block merge |
| Penetration Test | Pass all tests | Required for major releases |
