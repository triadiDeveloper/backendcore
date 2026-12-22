# Native passkeys and explicit device binding

Source status: IN_PROGRESS, unverified. NuGet audit access currently blocks the complete build/tests.
Do not treat the existing six migration sets as current: Identity, Security and Audit models changed.

Face ID, Touch ID/fingerprint and Windows Hello are authenticator capabilities. BackendCore delegates
WebAuthn verification to ASP.NET Core Identity and requires user verification. It never receives or
stores face images, fingerprint templates or raw biometric data, and cannot prove whether a ceremony
used a specific biometric modality or a PIN. No hardware attestation or device-bound-key claim is made.

Official API reference:
https://learn.microsoft.com/en-us/aspnet/core/security/authentication/passkeys/?view=aspnetcore-10.0

## Authority and configuration

Existing external IdP mode remains authoritative for its credentials. Native passkey routes are
registered only when SQL/authentication configuration exists and `Identity:Mode` equals `Native`.
The target account must have `NativeCredentialsEnabled` explicitly approved during provisioning.
No account is auto-enabled from username, email, Employee mapping or arbitrary claims.

Configure `NativePasskeys` through approved secret/configuration files or a protected provider:

- `RelyingPartyId`: explicit DNS name, e.g. localhost for isolated development.
- `AllowedOrigins`: exact HTTPS origins, e.g. https://localhost:7154; no wildcard or embedded credentials.
- `ApplicationId`, `EnvironmentId`: consumer/environment isolation; never share Triadi/MSA keys or data.
- `KeyRingPath`: absolute persistent directory writable only by the application identity, shared across replicas.
- `KeyProtectionCertificatePath`, `KeyProtectionCertificatePassword`: dedicated, valid private-key certificate
  protecting the Data Protection key ring; separate from HTTPS/JWE credentials. Provision backup/recovery.
- `FingerprintKeyBase64`: separately provisioned, random 32-byte HMAC key. Never commit, print or reuse signing keys.
- `FingerprintKeyId`: approved immutable key epoch. Changing a key requires coordinated review, drain and re-enrollment.
- `EnableDeviceBinding`: false by default. Explicit opt-in is mandatory.

Schema version 3 enables the native Identity passkey store. Generate actual incremental migrations
after successful build, review SQL, and apply only through an approved deployment principal.
Do not use startup migrations, EnsureCreated, fabricated snapshots or default administrator credentials.

## Ceremonies

All routes require JWT plus a live SQL session and live permissions. Mutating ceremonies require
authentication within five minutes with strong assurance. The native WebAuthn authentication exchange
uses HTTPS and signed challenge responses; generic business writes remain unregistered and do not
receive a plaintext fallback or exemption from their JWE/operation-bound step-up requirements.

| Method | Route under `/api/v1/security` | Permission |
|---|---|---|
| POST | `/passkeys/enrollment/options` | Security.Passkeys.Manage |
| POST | `/passkeys/enrollment/complete` | Security.Passkeys.Manage |
| GET | `/devices` | Security.Devices.Read |
| POST | `/devices/registration/options` | Security.Devices.Manage |
| POST | `/devices/registration/complete` | Security.Devices.Manage |
| POST | `/devices/{id}/revocation/options` | Security.Devices.Manage |
| POST | `/devices/revocation/complete` | Security.Devices.Manage |

No permission is automatically granted. Native lifecycle/bootstrap provisioning is still incomplete.
This is authenticated enrollment and operation verification, not an anonymous passkey login/token endpoint.
Native login, refresh integration, credential listing/removal/recovery, security notifications and
provider-owned external factor management remain mandatory open work.

Options responses contain `challengeId`, standard WebAuthn `options` and `expiresAt`. Completion
requests contain `challengeId` and `credentialJson` (JSON-serialized `PublicKeyCredential.toJSON()`).
The registration-options request requires `{ "consent": true }`. Browser code is supplied in
`samples/passkeys/client.mjs`; integrate the consumer's authenticated fetch adapter and accessible UI.
It does not persist tokens, secrets or biometric information. Browser cancellation is propagated.

Challenge state is protected by Data Protection, retained server-side and bound to tenant, user,
current session, policy version, operation, resource and challenge ID. The expiry is two minutes.
A conditional SQL update consumes it once across replicas, including failed verification attempts.
Issuance is limited to ten ceremonies per account per five minutes, regardless of session.

The server generates a random 256-bit device credential before its operation-bound passkey assertion.
Only its scoped HMAC digest is stored in the device record; pending credentials reside in protected
ceremony state. Registration returns metadata and sets a `__Host-BackendCoreDevice` Secure/HttpOnly/
SameSite=Strict cookie. No digest/credential is exposed in device listings. Binding includes application,
environment, issuer, subject, actor type, tenant/user/session, policy version and key epoch. There is no
browser fingerprinting, raw user-agent/IP collection or passive tracking.

A bound JWT session requires the cookie credential on subsequent requests. Devices expire after at
most 30 days, remain bound to the originating session and cannot bypass MFA or privileged step-up.
Revocation requires another operation-bound passkey assertion and revokes affected SQL sessions.
Enrollment revokes other sessions. Identity persistence, live authorization rechecks, session/device
mutation and metadata-only Audit.SecurityEvents use one serializable SQL transaction. Commit failures
are never automatically retried. Audit runtime grants must be append-only.

## Required verification before acceptance

New test source covers HMAC scope/key isolation and disposal, explicit consent, freshness, permission
denial, tenant mismatch, payload bounds, Identity v3 mapping and composite device/session relationships.
These tests have not run because restore/build stops at NU1900. No new pass count is claimed.

Still required: successful build/test and real migration generation, disposable SQL concurrent consume,
rollback/audit failure, sign-counter races, expired/forged/mismatched challenges and device theft/revoke,
browser authenticator matrix (Apple/Windows/Android/security keys), certificate/key recovery, compression
exclusions, redaction, credential lifecycle/recovery and durable notifications. No actual Face ID or
fingerprint hardware verification has occurred. Release remains HOLD.
