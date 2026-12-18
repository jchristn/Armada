# The vault

Version 2.0.0 keeps secrets for a tenant: tokens of other systems, passwords, signing keys, webhook secrets and the
credentials other Admirals use to reach this one. The Admiral encrypts each value under its
[master key](OPERATIONS.md#the-master-key-and-token-reveals), uses it for its own work (a peer's credential, a webhook
signature), and shows it to a person only through a recorded reveal. This page says what is stored and how, who can read a
value, how to let a script read one, what a stolen copy of the data exposes, and which private addresses the Admiral may
reach for a tenant.

## What is stored and how

```bash
printf '%s' "$NPM_TOKEN" | armada secret add ci-registry --kind Token --description "npm token for CI"
armada secret add signing --kind SigningKey --from-file ./key.pem
armada secret list
armada secret add ci-registry --replace            # asks for the new value without echo
armada secret remove ci-registry
```

A secret has an id (`sec_`), a name unique in its tenant (letters, digits, `.`, `-` and `_`, at most 128 characters), a
kind (`Token`, `Password`, `SigningKey`, `WebhookSecret`, `PeerCredential` or `Other`), a description, and a value of at
most 65,536 characters. The value is encrypted with AES-256-GCM under a key derived from the master key for the purpose
`secret`, and bound to the secret's id: a value copied onto another row does not open. The CLI takes the value from
standard input, a file or a prompt, never from an argument, so it stays out of the shell's history.

No list, read, event or log carries a value. A secret shows `HasValue` and, for a value of twelve characters or more that is
not a signing key, its last four characters (`ValuePreview`). A `PeerCredential` is also stored as a SHA-256 hash, so the
Admiral finds the peer that presented it without decrypting every row.

Writing, changing and deleting a secret take a tenant admin, signed in, with a fresh [elevation](AUTHORITY.md#elevation). No
token writes a secret, and no MCP tool does. Any member of the tenant lists secrets by name (`GET /api/v1/secrets`, the
`enumerate` type `secrets`). Deleting a secret deletes the reveal scopes that name it; the record of its reveals stays.

## Who reveals a secret

```bash
armada secret reveal ci-registry --reason "Setting up the new build agent"
armada secret reveals
```

`POST /api/v1/secrets/{id}/reveal` (also by name, and the socket command `reveal_secret`) returns the value to:

| Caller | Needs |
|---|---|
| A tenant admin's session (or a global admin's) | A fresh elevation and a reason of at most 1,000 characters. When the admin's account was changed from outside the tenant, the hold of `access.outsideChangeHoldHours` applies |
| A personal token | A [reveal scope](#letting-a-script-read-a-secret) that names the secret, set by an admin who still holds the role. No reason |

Every other credential is refused with `PersonOnly`: a harness, Harbor, provisioning or run token, and a user's session. A
token outside its scope gets `OutsideRevealScope`; a scope whose admin has since lost the role gets `RevealScopeSuspended`
until another admin sets it again. A reveal through the remote-access Proxy is refused. In hosted mode a global admin reveals
only in their own tenant, and another tenant's secret answers `404`. A value the Admiral cannot read, because it was
encrypted under another master key, answers `409` `NotRevealable` and says to write the value again.

Before the value leaves, the reveal is stored with the secret, who asked, the reason, the client and its address, the token
and the admin who scoped it, and the time. The answer is never cached (`Cache-Control: no-store`) or kept in the request
history. The event [`secret.revealed`](WEBSOCKET_API.md#secretrevealed) goes to the tenant's admins and the global admins,
without the value, and `armada_reveals_total` counts it with `what=secret`. `GET /api/v1/reveals` lists secret reveals
beside token reveals, with `SubjectKind` `secret`.

## Letting a script read a secret

A script that needs a secret at run time gets a personal token that may reveal only that secret:

```bash
armada token create --name release-script --reveal ci-registry,signing
armada token update crd_abc123 --reveal ci-registry       # replace the list
armada token update crd_abc123 --reveal ""                # take the right away
```

and reads the value with nothing else on standard output:

```bash
NPM_TOKEN="$(ARMADA_TOKEN=... armada secret reveal ci-registry)"
```

`PUT /api/v1/credentials/{id}/reveal-scope` sets the whole list, by id or name, at most 100 secrets. Only a tenant admin's
elevated session sets a scope, and only on a personal token of the tenant; a global admin's token takes a global admin.
`GET` on the same path shows the list to the token's owner and the admins, with `Suspended` on a row whose admin has lost
the role. `armada doctor` lists, under **Tokens That Reveal**, every token with a scope, the secrets it names and when it
last revealed one.

A scoped token is as good as the secrets it names. Where captains run under the account the token is stored on, they can
reveal with it too. Keep it on a machine and account of its own, the way [CONTAINMENT.md](CONTAINMENT.md) describes.

## What a copy of the data exposes

| Someone who has | Can read |
|---|---|
| The database alone, or a backup of it | Names, kinds, descriptions and previews of secrets, and the record of reveals. Not a value: it is encrypted |
| The database and the master key | Every secret's value, as well as every stored token |
| A personal token with a reveal scope | The secrets its scope names, until the scope is changed or the token revoked |

When the database and the key may both have leaked, replace each secret at its source and write the new value with
`armada secret add <name> --replace`, then revoke or rotate the tokens as [OPERATIONS.md](OPERATIONS.md#what-a-copy-of-the-data-exposes)
says.

## Outbound addresses

Every request the Admiral sends on a tenant's behalf (to an A2A peer, a push endpoint, a webhook) goes through one address
policy. By default it reaches public addresses only: loopback, private, link-local (including the cloud metadata address
169.254.169.254), and other internal ranges are refused, for addresses written in the URL and for the addresses a host name
resolves to. The address is checked again when the connection is made, so a name that resolves differently the second time
cannot reach an internal address. Redirects are followed for `GET` and `HEAD` only, at most five, each target checked; an
`Authorization` header is not carried to another origin.

A tenant whose peers live on a private network allows those addresses:

```bash
curl -X PUT "$ADMIRAL/api/v1/outbound/allowed-networks" -H "Authorization: Bearer $TOKEN" -H "Content-Type: application/json" \
  -d '{"Networks":[{"Network":"10.20.0.0/16","Reason":"Build farm"}]}'
```

An entry is an address (`10.20.0.5`, `fd00::5`) or a CIDR range (`10.20.0.0/16`), at most 100 per tenant, set by a tenant
admin (`PUT` replaces the whole list; the socket commands are `get_outbound_allowed_networks` and
`update_outbound_allowed_networks`). Host names are not accepted: the policy decides by address. A hosted Admiral ignores the list (`IgnoredInHostedMode`
is true) and reaches public addresses only.
