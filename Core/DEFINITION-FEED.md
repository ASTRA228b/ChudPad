# Hosted definition feed

The pad's offline set is `Assets/definitions.json`. The hosted endpoint at `https://chudgpt-landing.vercel.app/api/companions/checker/definitions?channel=stable` serves a signed JSON envelope:

```json
{"Payload":"BASE64_UTF8_DEFINITION_JSON","Signature":"BASE64_RSA_SIGNATURE"}
```

Sign the exact decoded payload bytes with RSA/SHA-256 and PKCS#1 v1.5 padding. The matching pinned public key is base64 DER SubjectPublicKeyInfo, at least 2048 bits. Keep the private signing key on the hosted backend. Never put it in a plugin, repository or response.

Supported rule matches are `exists` and `equals`. Metadata comparisons are ordinal; equals values ignore case. No scripts, regular expressions, remote assemblies or executable actions are accepted.

The payload follows the schema in the embedded file. Maximum 512 unique rules, 64 observations/player, 256 primitive properties/player, 256 characters/property value and 262,144 decoded payload bytes. The envelope is capped at 360,000 downloaded bytes. HTTPS is required and redirects are disabled.

The pad checks once on its first opening. Manual refresh is also available, limited to once per minute. A verified signed cache can be loaded at startup without contacting the service. Invalid/unavailable remote data leaves the current definitions in place. No player metadata is uploaded by this client.

The active companion schema is separate from ChudOS, accounts and payments. The pinned public key is in `Core/HostedDefinitions.cs`; the private signing key is protected outside the repositories. Hosted signature verification has passed. Compatibility with the game's Mono runtime still requires an in-game test.
