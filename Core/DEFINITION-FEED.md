# Hosted definition feed

The pad's offline set is `Assets/definitions.json`. A future ChudGPT-hosted endpoint can serve a signed JSON envelope:

```json
{"Payload":"BASE64_UTF8_DEFINITION_JSON","Signature":"BASE64_RSA_SIGNATURE"}
```

Sign the exact decoded payload bytes with RSA/SHA-256 and PKCS#1 v1.5 padding. The matching pinned public key is base64 DER SubjectPublicKeyInfo, at least 2048 bits. Keep the private signing key on the hosted backend. Never put it in a plugin, repository or response.

Supported rule matches are `exists` and `equals`. Metadata comparisons are ordinal; equals values ignore case. No scripts, regular expressions, remote assemblies or executable actions are accepted.

The payload follows the schema in the embedded file. Maximum 512 unique rules, 64 observations/player, 256 primitive properties/player, 256 characters/property value and 262,144 decoded payload bytes. The envelope is capped at 360,000 downloaded bytes. HTTPS is required and redirects are disabled.

Feed refresh is manual and limited to once per minute. A verified signed cache can be loaded at startup without contacting the service. Invalid/unavailable remote data leaves the current definitions in place. No player metadata is uploaded by this client.

This project does not deploy or modify any existing ChudGPT site/database. Actual hosted endpoints, key provisioning and in-game cryptographic compatibility need their own deployment/testing step.
