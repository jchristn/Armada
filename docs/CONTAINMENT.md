# Containment

Authority, guards and freezes are enforced at Armada's API. The operating system does not know them. A captain whose command
policy is `Bypass` runs any command its account can run, so what stops a captain that sets out to go around Armada is the
account it runs under.

| Level | Setup | What holds against such a captain |
|---|---|---|
| Shared account | The Admiral and captains run under one account on one computer | Nothing. Authority, guards and freezes govern and record what agents do through Armada |
| Separate account | Every captain runs on a Harbor under another account, and only the Admiral's account reads the Admiral's data | The Admiral's data, the master key and people's credentials, so person-only acts, guards and freezes hold. Authority holds for the Harbor as a whole and not between its runs |
| Separate host | Employees with wide authority run on a Harbor of their own, on another computer or in a virtual machine | A later phase of 2.0 adds it. A Harbor on another computer counts as Separate account today |

Shared account is allowed for everything. It is a fair choice for one person on a laptop. Use Separate account before an
employee may publish, before one may land on a protected branch, and before a standing order reads text from outside without a
person watching.

## Which level you have

`armada doctor` and `GET /api/v1/doctor` state the level, the fact that decided it and what the level protects. The authority
preview states it beside every grant. The weakest fact decides:

| What Armada finds | Level |
|---|---|
| `requireHarborForLaunch` is off | Shared account |
| An active captain runs inside the Admiral (an `ApiEndpoint` captain whose endpoint does not require a Harbor) | Shared account |
| An active vessel has its working directory on the Admiral's computer, so its commands run there | Shared account |
| A connected Harbor runs under the Admiral's account, or with administrator rights on its computer | Shared account |
| Another account can read or change the Admiral's data, and a Harbor runs on the same computer | Shared account |
| No Harbor is connected, or one does not say where it runs (it is older than 2.0.0) | Unknown |
| The Admiral or a Harbor runs in a container, outside hosted mode | Unknown |
| The Admiral runs on Windows and shares the computer with a Harbor | Unknown, because Armada does not read Windows permissions |
| None of these | Separate account |

Treat Unknown as Shared account. The doctor adds two warnings when they apply. Nothing in this version can grant
`Publish` or `SetStandingOrders`, so today they name `Land` and the other kinds:

- **Containment Recommendation** names employees that hold `Publish`, `SetStandingOrders`, or `Land` on a vessel with
  protected branches, while the level is not Separate account.
- **Shared Harbor** names an employee that holds `Land`, `Hire`, `Retire`, `Publish`, `ActForTeam` or `SetStandingOrders` and
  whose captains may run on the same Harbor as other employees' `Bypass` captains.

Two more doctor checks belong with these. **Tokens That Approve** lists every token that was lent an approval
([AUTHORITY.md](AUTHORITY.md#lending-an-approval-to-a-harness-token)) and warns while captains run under the account that
keeps it. **Master Key** names the file of the vault's master key and warns when other accounts can read it.

Armada advises and refuses nothing because of a level.

### What Armada cannot see

- Access control lists that open a file its permission bits close.
- An account that may become the Admiral's account: `sudo`, or membership of the `docker` group.
- A copy of the data directory, such as a backup, in a place others can read.
- A modified Harbor. A Harbor reports its own account, and Armada believes it.

## Recipe: Separate account

You need an administrator account on the computer. The examples call the second account `armada-run`.

### 1. Create the account

It must not be an administrator, and must not be in the `docker` group.

```bash
# Linux
sudo useradd --create-home --shell /bin/bash armada-run
```

```bash
# macOS: this asks for the password of the new account
sudo sysadminctl -addUser armada-run -password -
```

```powershell
# Windows, as administrator: this asks for the password of the new account
New-LocalUser armada-run
```

### 2. Close the Admiral's data

Run this as the account of the Admiral. A data directory that Armada 2.0.0 creates is closed already.

```bash
chmod -R go-rwx ~/.armada
```

On Windows, remove everyone but yourself, the system and administrators:

```powershell
icacls "$env:USERPROFILE\.armada" /inheritance:r /grant:r "${env:USERNAME}:(OI)(CI)F" "SYSTEM:(OI)(CI)F" "Administrators:(OI)(CI)F"
```

If `Vault.MasterKeyFile`, the logs, the docks or the repositories are elsewhere, close those too. The doctor names each path
that is open, when a global admin asks. With PostgreSQL, keep its password out of every file that `armada-run` can read.

### 3. Create the Harbor's credential

Make one while signed in as yourself, in **Settings > Access** or with the command that the Harbor app shows:

```bash
armada token create --kind harbor --harbor <HarborId>
```

A Harbor without a credential is accepted over the loopback address. Turn that off with `harbor.requireAuth: true` in
`settings.json` and restart the Admiral, because otherwise any process on the computer can connect as a Harbor.

### 4. Run the Harbor without a display

Sign in as `armada-run` once (`sudo -iu armada-run`). Install the CLIs your captains use and sign in to them there. They need
their own vendor sign-in and their own git credentials. Give the git credentials no right to push to protected branches.

Write `~/.armada-harbor/settings.json` of that account. Harbor adds the keys you leave out:

```json
{
  "ServerLinkUrl": "ws://127.0.0.1:7890/v1.0/harbor/connect",
  "HarborId": "hbr_...",
  "Name": "contributors",
  "AccessKey": "..."
}
```

Close the file with `chmod 600`. Then start `--headless`, which opens no window and stops on SIGTERM.

On Linux, as a systemd service in `/etc/systemd/system/armada-harbor.service`:

```ini
[Unit]
Description=Armada Harbor
After=network-online.target

[Service]
User=armada-run
ExecStart=/usr/bin/env armada-harbor --headless
Restart=on-failure

[Install]
WantedBy=multi-user.target
```

Add `Environment=PATH=...` when the CLIs are not on the default path, and start it with
`sudo systemctl enable --now armada-harbor`.

On macOS, as a launch daemon in `/Library/LaunchDaemons/armada.harbor.run.plist`, owned by root:

```xml
<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0">
<dict>
  <key>Label</key><string>armada.harbor.run</string>
  <key>UserName</key><string>armada-run</string>
  <key>ProgramArguments</key>
  <array>
    <string>/Applications/Armada Harbor.app/Contents/MacOS/Armada.Harbor</string>
    <string>--headless</string>
  </array>
  <key>EnvironmentVariables</key>
  <dict>
    <key>HOME</key><string>/Users/armada-run</string>
    <key>PATH</key><string>/opt/homebrew/bin:/usr/local/bin:/usr/bin:/bin</string>
  </dict>
  <key>RunAtLoad</key><true/>
  <key>KeepAlive</key><true/>
</dict>
</plist>
```

Load it with `sudo launchctl bootstrap system /Library/LaunchDaemons/armada.harbor.run.plist`.

A daemon has no login session, so a CLI that keeps its sign-in in the macOS Keychain may not find it. Use a runtime login with
a configuration directory or an API key for it (see [RUNTIME_LOGINS.md](RUNTIME_LOGINS.md)).

On Windows, make a scheduled task that runs `Armada.Harbor.exe --headless` at startup as `armada-run`, whether or not that
account is signed in.

### 5. Keep captains off the Admiral's account

1. Set `requireHarborForLaunch` to `true`.
2. Quit any Harbor that runs under your own account.
3. Clear the working directory of vessels that name a folder of yours. The Harbor clones their repository, or uses a checkout
   that you name in its settings.
4. For captains that use a model endpoint, turn on the endpoint's option that requires a Harbor.

### 6. Check it

1. `armada doctor` says `Level: Separate account`.
2. `sudo -u armada-run ls ~/.armada`, run from your own account, is refused. So is reading the master key file.
3. `sudo -u armada-run sudo -n true` fails.
4. Dispatch one small mission and see on its page that it ran on the new Harbor.

## A Harbor for an executive

Captains on one Harbor share an account, so one can read another run's token while that run lasts. A captain is then bounded by
the widest authority that runs beside it. Keep an executive apart from the contributors it directs:

1. Make a third account and run a second Harbor under it, as above. On one computer, each Harbor has its own account and
   credential.
2. Add a runtime login on each Harbor (`armada runtime-login add <name> --runtime <runtime> --harbor <HarborId>`), and give
   every captain the login of its Harbor (`armada captain update <captain> --login <login>`). A captain with a login runs only
   on that login's Harbor. When the Harbor is away, its work waits. A captain without a login may run on any Harbor.
3. Set the executive's captain priorities to its own captains, and let it wait when none is free.
4. Give those captains no contributor duty in their allowed duties.

The doctor's Shared Harbor warning goes away when no Harbor is left that both kinds of captain may use.

## Beside containment

The remote's own branch protection is the real stop for a direct push. Armada checks a vessel's protected branches only where
Armada lands work. See [SECURITY_REVIEW.md](SECURITY_REVIEW.md) and [UNTRUSTED_CONTENT.md](UNTRUSTED_CONTENT.md).
