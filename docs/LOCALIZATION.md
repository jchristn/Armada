# Localization

Armada's clients ship in English and eight other languages. This page says who writes a sentence, who translates it, and
how to check a screen. The catalog is `src/Armada.Core/Resources/i18n/armada.json`, and the dashboard, the mobile app, the
VS Code extension and the TUI all read it. It lives in Armada.Core because it belongs to no single client and not to the
server. The Admiral embeds it and serves it at `/dashboard/i18n/armada.json`, and the proxy ships a copy. English text is its own key.

## Who writes the words

| Text | Written by | In which language |
|---|---|---|
| Labels, buttons, help | The client | The catalog, in the language the client is set to |
| A sentence about something the server did or refused | The server sends a catalog key and its parameters. The client renders it | The client's |
| A push notification | The server sends the key and parameters in the payload, and the app words it. The English text goes along for a build that does not know the key | The device's |
| Text an employee writes for a person: a reason, a brief, a question with its options | The employee. Its prompt names the language | The person's |
| Names, titles, branches, captain output | Whoever wrote them | As written |
| Logs, error codes, audit rows | The server | English |

A server answer keeps its English sentence beside the key, so a script or a log still reads. The fields are `MessageKey`
and `MessageParams`. A parameter is a value (a name, a number, a UTC time, an enum value that has its own key) and never
part of a sentence. The client formats numbers and times.

## Where a person's language is kept

A person's language is `users.locale`. It is set from the first client they sign in with and changed in Settings. A client
may show another language on one device, and that choice stays on the device. `PushDevice.Locale` is the device's. When
someone has no language set, the employee writes in English.

1.8.0 wrote push text and several inbox sentences in English on the server. The columns, the fields and the change to
those sentences arrive with 2.0.0's second phase (AG-2.29 in `AGENTS_PLAN.md`).

## Check a screen in the pseudo-locale

The locale `en-XA` shows every catalog message with accented letters, in brackets and about a third longer:
`[Ñééđš Ýóú~~~]`. It is generated from the English text, so nothing has to be translated first. Text without brackets did
not come from the catalog: it is either data or a sentence someone forgot. Text whose closing bracket is cut off does not
fit.

| Client | Turn it on |
|---|---|
| Dashboard | `localStorage.setItem('armada_locale', 'en-XA')` in the browser's console, then reload |
| Mobile app | A development build lists it in the language picker |
| TUI | Set `locale` to `en-XA` in the TUI's preferences file |

Choose another language in the client's own picker to leave it.
