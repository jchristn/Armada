# Localization

Armada's clients ship in English and 13 other languages: Spanish, Simplified and Traditional Chinese, Cantonese, Japanese,
German, French, Italian, Brazilian Portuguese, Russian, Malay, Hindi and Arabic. All but English are marked beta until a native
speaker has reviewed them. This page says who writes a sentence, who translates it, and
how to check a screen. The catalog is the folder `src/Armada.Core/Resources/i18n`: `index.json` lists the languages, and
`<code>.json` holds the translations of one. A client reads the list and the language it shows, and the dashboard, the mobile app, the
VS Code extension, the TUI and the Harbor app all read it. It lives in Armada.Core because it belongs to no single client and not to the
server. The Admiral embeds it and serves it under `/dashboard/i18n/`, and the proxy ships a copy. Both still answer
`/dashboard/i18n/armada.json`, every language in one file, for clients from before the catalog was split. English text is its own key.

## Who writes the words

| Text | Written by | In which language |
|---|---|---|
| Labels, buttons, help | The client | The catalog, in the language the client is set to |
| A sentence about something the server did or refused | The server sends a catalog key and its parameters. The client renders it | The client's |
| A push notification | The server words the title and body, because the phone shows them without starting the app. The key and parameters go along, and the app uses them once it is open | The device's, else the person's, else English |
| Text an employee writes for a person: a reason, a brief, a question with its options | The employee. Its prompt names the language | The person's |
| Names, titles, branches, captain output | Whoever wrote them | As written |
| Logs, error codes, audit rows | The server | English |

A server answer keeps its English sentence beside the key, so a script or a log still reads. The fields are `MessageKey`
and `MessageParams` (an inbox item also has `TitleKey`). A parameter is a value (a name, a number, a UTC time, an enum value that has its own key) and never
part of a sentence. The client formats numbers and times.

[GLOSSARY.md](GLOSSARY.md#for-translators) defines the words of an organization and lists how each language says them today. Use
those words in a new translation. When you change one in the catalog, run `scripts/common/generate-glossary.py`.

## Where a person's language is kept

A person's language is `users.locale`. It is set from the first client they sign in with and changed in Settings. A client
may show another language on one device, and that choice stays on the device. `PushDevice.Locale` is the device's. When
someone has no language set, the employee writes in English.

The first sign-in stores the language the client shows, or the first one of its `Accept-Language` header that Armada ships.
Later sign-ins leave it alone. A person changes it under **Your language** in the dashboard's Settings and in the mobile
app's Preferences, and any client can send `Locale` to `PUT /api/v1/users/{id}`. Every prompt whose answer a person reads
(conversations and captain chat) names it.

## Add a sentence the server writes

Every sentence on a push, an inbox item or a push test is declared in `ServerMessages`
(`src/Armada.Core/Services/Localization/`). The constant is the English template and also the catalog key:

1. Add the constant, such as `"Mission \"{{mission}}\" failed."`. Write a whole sentence. If part of it can be missing,
   declare a second sentence.
2. Add its translation to every `<code>.json` of the catalog, with the same placeholders.
3. Build it with `new ServerMessage(ServerMessages.MissionFailedBody, "mission", title)`. A missing or extra value throws.

`Services.ServerMessages` fails when a locale lacks a sentence, when an inbox kind or push kind has no key, or when a file
that builds them assigns plain text. Clients word a sentence with `serverWords` (dashboard, mobile, VS Code) or
`ServerWords` (TUI).

### Still English

| Text | Why |
|---|---|
| `FailureReason` on missions, and the test output and job reasons quoted as a parameter | Stored text, often with captain or tool output in it |
| The long title and detail of a model alert record | The inbox and the push have their own translated, shorter sentences |
| API error messages | A client words them by their error code |
| Event and audit messages, logs | Records |
| The CLI (`armada`) | It has no translations |
| The Harbor app's Activity log and Copy Diagnostics | A log, and a report to paste into a bug |

## Add text to the TUI

Pass the English text to `T(...)`, as a whole sentence with `{{name}}` placeholders, and add it to every locale of
the catalog. Draw an enum value with `StatusBadge.Label(status, loc)` or `T(value.ToString())`, and add the value too.

`Tui.TextCatalog` reads the TUI sources and fails when

- a text is not in the catalog of every locale,
- a text is joined to other text, or has values written into it, without `T(...)`,
- "New ..." or "Delete ..." of an entity screen, or a value of an enum the TUI writes as words, has no translation, or
- a translation does not keep the placeholders of its English text.

Keep a translation short where the text is a column title, a button, a filter or a status: labels, filters and columns
grow for a translation when the line has room, but at 80 columns it may not, and the text is then cut with "...".

What is not prose (product names, key names, example values, prompts an employee reads, names of stored records) is
listed in `TuiTextAllowlist` with the reason. An entry that no longer matches anything fails too. The check reads tokens
and not types, so it does not see a single lowercase word outside `T(...)`, or a text the server sends.

## Add text to the Harbor app

The Harbor app embeds the catalog and reads it with the TUI's `LocalizationService` (`Armada.Client.Localization`).
`HarborText` translates the text a control shows when it is set (a label, a button, a tooltip, a placeholder, an
accessible name, a window title, a tab, menu or tray text), so pass the English text as it is. Write a sentence with values
as one `HarborText.T("Connected to {{server}}", "server", server)`. Translate combo box items and text drawn on a chart
with `HarborText.T(...)` yourself. Mark a control that shows data (a name, a path, output) with
`HarborText.SetVerbatim`. Format numbers and dates with `HarborText.Number`, `HarborText.DateTimeText` or
`HarborText.Culture`. Text that Core or the client builds for the Harbor app (the capability summary, refusal text, the
freeze notice, reconnect delays, sign-in and pairing problems, the charts' notices, the local Admiral's reason, runtime
details) is a `ServerMessage` keyed by a `HarborMessages` sentence. Each step of a URL validation is one keyed by a
`UrlProbeMessages` sentence. Show it with `HarborText.Say(message)`, as the other clients word a server message. Chart
numbers, durations, times, hover text and accessible summaries come from `HarborChartText`, never from the English
`Summary()`, `Tooltip()` or `ChartFormat` of Core's chart models. A button that opens something says `Open|verb` (German
"Öffnen"); plain `Open` is the state of an open item ("Offen"). An enum or state name from the Admiral
goes through `HarborUi.StateLabel`. The Activity log stays English, as the event logs of the TUI and the dashboard do;
write its lines with `HarborText.English`. The Language setting is `auto` (the system's language, as VS Code's `armada.language`) or a
shipped code; `LocaleChoice` resolves it.

`Harbor.TextCatalog` applies the TUI's rules to `src/Armada.Harbor` (sources and window markup); what may stay English
(logs, the Activity log, the command line of `harbor secret`, product names) is in `HarborTextAllowlist` with the reason.
It also fails when a Harbor source shows that English from Core or the client, and when the Core and client files that
build those sentences join English instead of building a message.

## Add text to the dashboard and the mobile app

Pass the English text to `t(...)` as a literal, a whole sentence with `{{name}}` placeholders, and add it to every
language of the catalog. A one-word text may be a term of the locale; text with a space must be a phrase. The test
`src/i18n/completeness.test.ts` of the dashboard reads the dashboard's and the mobile app's sources and fails on a literal
passed to `t(...)` (also both arms of `t(cond ? 'a' : 'b')`), a literal `title`, `aria-label` or `placeholder` that reads
as words, or a keyed storage or usage message, that some locale lacks. A text built in a variable is not seen: check it
with a catalog test of its own, as `src/lib/missionFlowCatalog.test.ts` does. The VS Code extension's `package.nls.*.json`
files carry the same keys as `package.nls.json`.

## Add a language

1. Add it to `index.json`: the code, its English name, its name in itself, `dir` (`rtl` when it is written from right to
   left), other tags that mean it, and `beta` until a native speaker has reviewed it.
2. Add `<code>.json` with every phrase, term and section of another language. A plural needs every form that
   the language has: `one` and `other` in Portuguese and Hindi, `other` alone in Malay, `one`, `few`, `many` and `other` in Russian, all six
   in Arabic. A form that `PluralRules` (.NET) and `pluralCategory` (`catalog.ts`) do not know yet is added to both.
3. Add its line to `bundledLocales.ts` of the mobile app, and its code to `armada.language` in the VS Code extension's `package.json`.
4. Run `npm run words` in `src/Armada.VSCode` and `scripts/common/generate-glossary.py`.

`Services.PersonLocale` fails when a language of the baseline is not shipped, when a file lacks a message that the other languages
have, or when a translation loses a placeholder or a plural form.

## Languages written from right to left

Arabic turns the dashboard, the VS Code pages, the Harbor app and the mobile app around. The mobile app turns when it next starts, and its
language picker says so. The TUI does not offer Arabic: terminals do not agree on who puts such text in order, and many show
it backwards.

In the dashboard's style sheets write `margin-inline-start`, `inset-inline-end` and `text-align: start`, never `margin-left`, `right` or
`text-align: left`. A test fails on the physical forms. `rtl.css` holds what does not follow from that: charts, code, identifiers
and paths keep running from left to right. Give an arrow that points along the line the class `rtl-flip`. Digits stay 0 to 9
(`formatLocale`), as in the ids and versions around them.

## Check a screen in the pseudo-locale

The locale `en-XA` shows every catalog message with accented letters, in brackets and about a third longer:
`[Ñééđš Ýóú~~~]`. It is generated from the English text, so nothing has to be translated first. Text without brackets did
not come from the catalog: it is either data or a sentence someone forgot. Text whose closing bracket is cut off does not
fit.

| Client | Turn it on |
|---|---|
| Dashboard | `localStorage.setItem('armada_locale', 'en-XA')` in the browser's console, then reload |
| Mobile app | A development build lists it in the language picker |
| TUI | Set `Locale` to `en-XA` in the TUI's preferences file (`~/.armada/tui.json`, or the file `ARMADA_TUI_PREFERENCES` names) |

Choose another language in the client's own picker to leave it.
