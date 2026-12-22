// Supply an authenticated fetch adapter from the consumer app. Tokens are never stored here.
function requireWebAuthn() {
  if (globalThis.isSecureContext !== true ||
      typeof globalThis.PublicKeyCredential?.parseCreationOptionsFromJSON !== "function" ||
      typeof globalThis.PublicKeyCredential?.parseRequestOptionsFromJSON !== "function") {
    throw new Error("A secure browser with WebAuthn JSON support is required.");
  }
}

async function post(fetchAuthenticated, path, body, signal) {
  const response = await fetchAuthenticated(`/api/v1/security/${path}`, {
    method: "POST",
    credentials: "same-origin",
    headers: { "Content-Type": "application/json" },
    body: body === undefined ? undefined : JSON.stringify(body),
    signal,
  });
  if (!response.ok) throw new Error(`Authenticator request rejected (${response.status}).`);
  return response.status === 204 ? undefined : response.json();
}

function serialized(credential) {
  if (typeof credential?.toJSON !== "function") throw new Error("Authenticator did not provide a supported credential.");
  return JSON.stringify(credential.toJSON());
}

export async function enrollPasskey(fetchAuthenticated, signal) {
  requireWebAuthn();
  const challenge = await post(fetchAuthenticated, "passkeys/enrollment/options", undefined, signal);
  const credential = await navigator.credentials.create({
    publicKey: PublicKeyCredential.parseCreationOptionsFromJSON(challenge.options), signal,
  });
  await post(fetchAuthenticated, "passkeys/enrollment/complete", {
    challengeId: challenge.challengeId, credentialJson: serialized(credential),
  }, signal);
}

export async function registerDevice(fetchAuthenticated, explicitConsent, signal) {
  requireWebAuthn();
  if (explicitConsent !== true) throw new Error("Explicit device registration consent is required.");
  const challenge = await post(fetchAuthenticated, "devices/registration/options", { consent: true }, signal);
  const credential = await navigator.credentials.get({
    publicKey: PublicKeyCredential.parseRequestOptionsFromJSON(challenge.options), signal,
  });
  // The credential for future device binding is delivered only as a server-set HttpOnly cookie.
  return post(fetchAuthenticated, "devices/registration/complete", {
    challengeId: challenge.challengeId, credentialJson: serialized(credential),
  }, signal);
}

export async function revokeDevice(fetchAuthenticated, deviceId, signal) {
  requireWebAuthn();
  if (typeof deviceId !== "string" || !/^[0-9a-f-]{36}$/i.test(deviceId)) throw new Error("Invalid device identifier.");
  const challenge = await post(fetchAuthenticated, `devices/${deviceId}/revocation/options`, undefined, signal);
  const credential = await navigator.credentials.get({
    publicKey: PublicKeyCredential.parseRequestOptionsFromJSON(challenge.options), signal,
  });
  await post(fetchAuthenticated, "devices/revocation/complete", {
    challengeId: challenge.challengeId, credentialJson: serialized(credential),
  }, signal);
}
