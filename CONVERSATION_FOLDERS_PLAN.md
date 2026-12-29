# Conversation Folders Plan (v2.1.0)

Status: being built, see the ticks under Work order. Written 2026-12-29 against `main` at `cbcb01839`.
Branch: `feature/v2.1.0`, created as the first step. All work happens there.
Release: Armada 2.1.0. Joel asked for this version number and for every version surface to say it.

## Goal

A person who runs several conversations about one topic can keep them in folders, in the conversation list of an
executive (the old Ask Armada). They can create, nest, rename, collapse, expand, reorder and delete folders, and drag
conversations into, out of and between them. The dashboard, REST, MCP, WebSocket, mobile app, VS Code extension, TUI, CLI
and the three SDKs all work on the same folders.

Today that list is flat everywhere: pinned first, then most recent message.

## Decisions

Joel answered these on 2026-12-29.

| Question | Answer |
|---|---|
| Whose folder is it? | One person's, with one executive |
| Nesting | Yes, from the first version |
| Order of conversations | The dragged order inside a folder. Outside folders, pinned and then most recent, as today |
| Dragging | Into, out of and between folders |
| Deleting a folder | Deletes its conversations by default. The dialog also offers to keep them |

Nesting raises three details that were not discussed. The plan uses these answers; say so if one is wrong.

1. **Depth:** at most 5 levels. The list is narrow (280 pixels by default, 40 columns or fewer in a terminal), and deeper
   levels leave no room for titles. It is one constant, so it can be raised later.
2. **Deleting a folder with subfolders** deletes the whole branch: subfolders and all conversations in them.
3. **Keeping the conversations** removes only the chosen folder. Its conversations and subfolders move up one level.

## Behavior

### Folders

- Private to the person who made them. Sharing a conversation with the office does not share or reveal its folder.
- Names are trimmed, 1 to 100 characters, and need not be unique.
- At most 200 folders per person and executive, and 1000 conversations directly in one folder.
- A new folder goes to the top of its parent. In any folder, subfolders stand above conversations. At the top level,
  folders stand above unfiled conversations.
- Collapsed or expanded is stored on the server, so it is the same in every client.
- A folder can move under another folder, or back to the top level, with everything in it. It cannot move into itself or
  into its own branch, or anywhere that would push its deepest subfolder past level 5.

### Conversations in folders

- A conversation is in one folder or none, always one of the same person and executive.
- One added to a folder goes to the top unless a place is given. New messages do not move it.
- A pin still protects it from automatic archiving and deletion, and is still shown. It does not change its place.
- An archived one keeps its folder and place. It is hidden until archived ones are shown.
- Retention works as today. A folder protects nothing, and an empty folder stays.

### Deleting

- The confirmation names the folder and counts everything below it: conversations, subfolders, and how many conversations
  are pinned or archived. Archived ones may not be on screen, so the person has to be told.
- Running turns are cancelled and reading docks released, as for a single delete. Work that was started is untouched.
- The deepest folders go first, and a folder goes only when it is empty. If something fails midway, what remains is a
  valid tree and the same request can be sent again.

## Data model

Migration 322, `ConversationFoldersSchema.cs`. The last shipped one is 321; check the number when work starts.

`conversation_folders`

| Column | Type | Notes |
|---|---|---|
| `id` | text, key | Prefix `cfl_`, added to `Constants.cs` |
| `tenant_id`, `user_id`, `employee_id` | text, not null | The owner, and the executive |
| `parent_folder_id` | text, null | Null at the top level |
| `name` | text, not null | |
| `position` | integer, not null | Order among the folders with the same parent |
| `collapsed` | integer, not null, default 0 | |
| `created_utc`, `last_update_utc` | timestamp, not null | |

Index: `(tenant_id, user_id, employee_id, parent_folder_id, position)`.

`conversations` gains `folder_id` (text, null) and `folder_position` (integer, not null, default 0), indexed on
`(tenant_id, folder_id, folder_position)`. Existing conversations stay unfiled, so there is no data step.

Three rules for this layer:

1. **The general conversation `UPDATE` never writes `folder_id` or `folder_position`.** `UpdateAsync` saves a row that was
   read earlier, so a rename or a finishing turn would undo a move made in between. The columns get their own statement, as
   `cli_permission_policy` already has.
2. **Moves are relative.** A request says "in front of this one", never "position 7". The server shifts the rows from that
   place on, then writes the moved ones. Gaps in the numbers are harmless.
3. **Every change to one person's folders with one executive runs under one lock.** Locking single rows is not enough with
   nesting: two moves at once (A into B, and B into A) would each pass the check and together make a loop. On PostgreSQL use
   `pg_advisory_xact_lock` on person and executive, as `EmployeeMethods` does. SQLite has its write gate. The checks for
   loops, depth and limits run inside the lock.

Reads must still survive a damaged tree: a folder whose parent is missing or that is part of a loop is shown at the top
level. `TenantPurgeService` sweeps tables by `tenant_id`, so a purge covers the new table; add it to that test.

## REST

Every route needs an authenticated caller and sees only that caller's folders. Anyone else's is `404`.

| Method and path | Does |
|---|---|
| `POST /api/v1/conversation-folders/enumerate` | Pages the folders in tree order. Filter: `EmployeeId` |
| `POST /api/v1/conversation-folders` | Creates one: `Name`, optional `EmployeeId` (the built-in executive otherwise) and `ParentFolderId` |
| `GET /api/v1/conversation-folders/{id}` | Reads one |
| `PUT /api/v1/conversation-folders/{id}` | Changes `Name`, `Collapsed`, `ParentFolderId`, `BeforeFolderId` |
| `DELETE /api/v1/conversation-folders/{id}` | Deletes the branch. `?keepConversations=true` moves the contents up one level |
| `POST /api/v1/conversations/move` | Files, unfiles or reorders up to 1000 conversations |

In the `PUT`, absent fields stay as they are. An empty `ParentFolderId` means the top level. `BeforeFolderId` must have the
same parent as the result, and an empty one means last. A new parent without a place means the top.

A folder in a response has `ParentFolderId`, `Depth`, `Position`, `ConversationCount` (directly in it), and totals for its
branch: `TotalFolders`, `TotalConversations`, `TotalUnread`, `TotalArchived`, `TotalPinned`. One grouped query fills these
for the whole tree. `ConversationCount`, `TotalConversations` and `TotalUnread` leave archived ones out.

Moving conversations:

```json
{ "ConversationIds": ["ath_1", "ath_2"], "FolderId": "cfl_9", "BeforeConversationId": "ath_7" }
```

- `FolderId` must be present, and `null` or empty takes them out of their folder. An absent field is `400`, so a typo cannot
  unfile anything.
- Without `BeforeConversationId` they go to the top, in the order given; an empty one means last. An id is `400` when
  unfiling, or when that conversation is not in the folder.
- All or nothing. An unknown conversation is `404`, one with another executive is `400`, a full folder is `409`.

A delete can reach thousands of conversations, so one request deletes at most 1000 and answers `200` with `Complete`,
`DeletedFolders`, `DeletedConversations`, `RemainingConversations` and `Skipped`. Clients repeat it until `Complete` and
show progress.

Existing routes change only by addition:

- `Conversation` gains `FolderId` and `FolderPosition`, filled only for its owner.
- Creating a conversation accepts `FolderId`.
- `conversations/enumerate` accepts `FolderId` (only that folder, in its order) or `Unfiled: true`. Both together are `400`.
  With neither, results and order are as today, so a 2.0.0 client sees no difference.
- `PUT /conversations/{id}` does **not** take `FolderId`. One route owns moves.

## MCP and WebSocket

| Tool | Arguments (* required) |
|---|---|
| `enumerate`, `entityType: conversation_folders` | `employeeId`, paging |
| `create_conversation_folder` | `name`*, `employeeId`, `parentFolderId` |
| `update_conversation_folder` | `folderId`*, `name`, `collapsed`, `parentFolderId`, `beforeFolderId` |
| `delete_conversation_folder` | `folderId`*, `keepConversations`. The first sentence of its description says that subfolders and conversations are deleted |
| `move_conversations` | `conversationIds`*, `folderId`* (empty to unfile), `beforeConversationId` |

`create_conversation` gains `folderId`; `enumerate conversations` gains `folderId` and `unfiled`. The tools are
`PeopleOnly`, like `update_conversation`: an employee has no reason to rearrange a person's list.

Each route gets its WebSocket command. One new event, `conversation.folders.changed` with `employeeId`, goes only to the
folders' owner after any folder change, move or folder delete. It tells clients to read again, because a move shifts rows
that the request never named.

**Privacy.** `ConversationService.SendToReaders` sends the owner and the office members the same payload. With `FolderId` on
`Conversation`, `conversation.changed` would show members how the owner files things. Members must get a copy without the
folder fields. The same holds for `SharedWithMe` lists and for the detail of a shared conversation.

## Server structure

- `ConversationFolderService` (Core, `Services/Ask`) owns folders, moves, limits and the event. `ConversationService`
  already has about 1,320 lines.
- `ConversationFolderTree` (Core) is the pure part: tree order, depth, loops, branch totals.
- `ConversationDeletion` (Server, `Ask`) owns "cancel the turn, then delete". Three places do that today (the single
  route, the bulk route, the MCP tool). All of them and the folder delete call it.
- `IConversationFolderMethods` with SQLite and PostgreSQL implementations, including moves.
- `ConversationFolderRoutes` and `McpConversationFolderTools`, in files of their own.
- Registries that need lines: `RouteAuthorizationRegistry`, `McpToolAuthorizationRegistry`, `IdempotencyRegistry`,
  `BodyReferenceCatalog`, `BodyReferenceGuard`, `ListFilterCatalog`, `WebSocketCommandCatalog`, `WebSocketSurface`,
  `WebSocketEventRecords`, `McpEnumerateFilters`, `ErrorCodeRegistry`.

## Clients

### What every client does

| | Dashboard | Mobile | VS Code | TUI | CLI |
|---|---|---|---|---|---|
| See the tree, with counts and unread totals | yes | yes | yes | yes | `folders list` |
| Expand and collapse | click, arrow keys | tap | native tree | arrow keys, click | `folders update` |
| Create, nest, rename | yes | yes | yes | yes | yes |
| Delete, with both choices | yes | yes | yes | yes | yes |
| Start a conversation in a folder | yes | yes | yes | yes | `say --folder` |
| Move by command | menu | sheet | command | dialog | yes |
| Move by dragging | yes | yes, with a grip | yes | mouse, where supported | no |
| Exact place inside a folder | drag, menu, keys | drag, menu | drop onto a row, menu | keys, mouse | `--before` |

The TypeScript clients (dashboard, mobile, VS Code) share one pure module, `src/Armada.Dashboard/src/lib/conversationFolders.ts`:
build the rows from folders and conversations, decide which drops are allowed, turn a drop into a request, and apply it to
the list at once. The TUI gets a C# port, as `AskThreadListLogic` already is for `askThreads.ts`. The existing sort in
`askThreads.ts` stays for the unfiled part and for search results.

Rules shared by all:

- **Loading.** Read the folders, then the unfiled conversations, then each expanded folder. Grouping the first page of 50
  in the client would make older filed conversations look missing. Each part has its own "Load more".
- **Search** is one flat list, each result with its folder's path. **Shared with me** has no folders.
- **A refused move** puts the list back as it was and shows the error.
- **An older server.** Against a 2.0.0 Admiral the folder route is `404`; the client shows the flat list and no folder
  controls. The mobile app also still supports 1.x.

### Dashboard

```
Conversations                      [refresh]
[+ New]  [+ Folder]
[ search ]
v Release 2.1            6   (2)   ...
    > Docs               2         ...
      Changelog wording
      Image tags
> Hiring                 7         ...
  Pinned question
  Yesterday's question
```

The folder menu has **New conversation here**, **New folder here**, **Rename**, **Move to...**, **Move up**, **Move down**
and **Delete**. Counts and unread totals cover the whole branch. When the open conversation is inside a collapsed folder,
the nearest visible folder is highlighted. **Select all** covers only the rows on screen.

| Drag | Onto | Result |
|---|---|---|
| Conversation, or several ticked ones | The middle of a folder row | Top of that folder |
| Conversation | Between two conversations in a folder | Exactly there |
| Conversation | The unfiled area | Leaves its folder, and takes its place by date |
| Folder | The middle of a folder row | Becomes its first subfolder |
| Folder | Between two folders | Exactly there, at that level |
| Folder | Itself, its own branch, or too deep | Not accepted, and shown as such |

- Native HTML drag events, as in `EmployeePriorityEditor` and `OrgChartCanvas`. No new library.
- A line shows where a row will land and an outline shows a folder that will receive it. Hovering over a collapsed folder
  for 600 ms opens it for the drag, without saving that. The list scrolls near its edges.
- Dragging is off during a search, in **Shared with me** and while a name is edited.
- Rows are buttons, and Firefox does not reliably start a drag inside a button. Check that first; if it fails, add a grip
  that is not a button.
- Keyboard: Left and Right collapse and expand (mirrored for Arabic), Alt+Up and Alt+Down move a row. Each move is
  announced to screen readers.

Split the component into `AskFolderRow`, `AskThreadRow` and `AskThreadList`, and keep folder state in a
`useConversationFolders` hook: `AskArmada.tsx` already has 1,086 lines.

### Mobile app

`ThreadList.tsx` stays a `FlatList`, over the rows from the shared module. Tapping a folder opens or closes it. Swipe and
long press keep their meanings, and a folder row gets the same action sheet.

- **Move to folder** in the action sheet opens a picker of the tree, with "No folder" and "New folder" in it.
- **Dragging** needs its own mode, because a swipe pins or deletes and a long press opens the actions. An **Organize**
  button shows a grip on each row, and dragging by the grip works as on the dashboard. `react-native-gesture-handler` and
  `react-native-reanimated` are installed already. It follows the reduce motion setting.
- Screen readers get Move up, Move down and Move to folder as row actions.
- State lives in `AskContext`, beside the thread list. Check phone and tablet, both orientations.

### VS Code extension

`ConversationsTreeProvider` holds only conversations today. Its elements become folders and conversations.

- **This view lists the conversations of all executives**, and folders belong to one. When more than one executive has
  conversations or folders, the top level becomes one node per executive. With only one, nothing extra is shown.
- Dragging uses `TreeDragAndDropController` and supports multi-selection. VS Code tells an extension which row was dropped
  on, never "between two rows". So: onto a folder means into it, onto a conversation means in front of it, onto the empty
  area or an executive means out of all folders. Dropping a folder on a folder nests it, and **Move Up** and **Move Down**
  set the order of folders.
- Expanding and collapsing in the tree is saved through `onDidExpandElement` and `onDidCollapseElement`. VS Code remembers
  that state by item id and ignores a later value, so a change from another client needs a new id for that item.
- New commands for New Folder, New Folder Here, Rename, Move to Folder, Move Up, Move Down, Remove from Folder, Delete, and
  New Conversation Here, with menus and titles in `package.json` and all `package.nls` files. The existing commands take
  every selected row to be a conversation, so they must skip folders.

### TUI

`AskThreadListView` draws the tree with indentation and `+` / `-` markers. Check TUIKit's `Tree` widget first and use it if
it can hold these rows; otherwise note the gap for TUIKit.

| Key | Does |
|---|---|
| `Left` / `Right` | Collapse or go to the parent / expand |
| `Enter` | Opens a conversation, or toggles a folder |
| `N` | New folder, inside the folder at the cursor |
| `m` | Move to folder: a filter list of paths |
| `Alt+Up` / `Alt+Down` | Move the row within its folder |
| `e`, `Del`, `.` | Rename, delete and the row menu, now for folders too |

- `n` with the cursor in a folder starts the new conversation there.
- Dragging with the mouse: press on a row, release on another. Terminals differ in what they report, so the keys are the
  main way and nothing depends on the mouse.
- In **All executives**, folders are grouped under their executive's name.
- The status bar shows the folder keys only while the list has focus, and the search box says how to leave it. Check
  `Alt+Up` and `Alt+Down` in macOS Terminal and iTerm2; the row menu holds the same actions if a terminal swallows them.

### CLI

```
armada executive folders list <executive>
armada executive folders create <executive> "<name>" [--parent <folder>]
armada executive folders update <executive> <folder> [--name <text>] [--parent <folder>|--top] [--before <folder>|--last] [--collapse|--expand]
armada executive folders delete <executive> <folder> [--keep-conversations] [--yes]
armada executive folders move <executive> <conversation>... (--to <folder> | --out) [--before <conversation>|--last]
armada executive conversations <executive> [--folder <folder> | --unfiled]
armada executive say <executive> "<message>" --folder <folder>
```

A folder is given by id or by path, such as `"Release 2.1/Docs"`. Names may repeat, so a path that fits several is refused
with the ids of each. `list` prints the tree. `delete` states the counts and asks, or needs `--yes` in a script. `--json`
works as elsewhere. Add rows to the help in `Program.cs`.

### SDKs and the rest

- `Armada.Client` (`client.ConversationFolders`, and `Conversations.MoveAsync`), `sdk/typescript`, and `sdk/python`
  through `generate-python-sdk.sh`.
- The three `parity.json` manifests, through their generators in `scripts/mobile`, `scripts/tui` and `scripts/vscode`.
- The remote-access proxy: a test that the new routes pass through it. The API Explorer reads the generated catalog.
- Conversations that start in Slack, Teams or a standing order arrive unfiled, and can be filed like any other.
- `Armada.DemoSeed` gets a few nested folders, so store screenshots can show them.
- New text goes through translation into all 13 language files, then `npm run words` for VS Code.

## Version 2.1.0

`docs/RELEASING.md` lists where the version is written, and `Services.ReleaseVersion` fails when most of those places
disagree with `ProductVersion`. Change them together, early on the branch, so everything built from it says 2.1.0.

| Area | Files |
|---|---|
| Server and all .NET projects | `ProductVersion` in `src/Armada.Core/Constants.cs`; `<Version>` in `src/Directory.Build.props` (all csproj files take it from there) and in `src/Armada.Helm/Armada.Helm.csproj`, which has its own |
| NuGet packages | `Armada`, `Armada.Client`, `Armada.Core` take the versions above. Check each packed file, and any version in the three `PACKAGE.md` |
| npm projects | `package.json`, and two places in each `package-lock.json`, of `src/Armada.Dashboard`, `src/Armada.VSCode`, `src/Armada.Mobile`, `src/Armada.Onboarding/portal`, `sdk/typescript` |
| Python SDK | `sdk/python/pyproject.toml` |
| Mobile app | `RELEASE_VERSION` and `STORE_VERSION` in `src/Armada.Mobile/app.config.ts`. The stores count build numbers themselves |
| VS Code extension | `package.json` above, a `## 2.1.0 (unreleased)` heading in `src/Armada.VSCode/CHANGELOG.md`. The built `armada-vscode-2.1.0.vsix` is git-ignored output and is not committed |
| Compose files | `docker/armada/compose.yaml`, `docker/armada/compose.split.yaml`, `docker/proxy/compose.yaml`, `docker/demo/compose.yaml`, with their comments, and the examples in `docker/update.sh` and `docker/update.bat` |
| Kubernetes | Every `image:` line in `k8s/`, `newTag` in `k3s/kustomization.yaml`, the examples in `minikube/start.sh` and `start.bat` |
| Install checks | The image tag named in `scripts/common/install-verify/verify-docker.sh` |
| API documents | Version lines and health examples in `docs/REST_API.md`, `docs/MCP_API.md`, `docs/PROXY_API.md`, `Armada.postman_collection.json` |
| Front pages | `README.md` (the line under the title and a "What's new" entry), `DOCKERHUB_README.md`, `GETTING_STARTED.md`, `FAST_TRACK_SETUP.md`, `BUILDING_INSTALLERS.md`, `docs/DOCKER.md`, `docs/KUBERNETES.md`, the READMEs of the SDKs, wherever they name the current version |
| The version test | `Services.ReleaseVersion` itself has `2.0.0` written in one check and in a case name |
| Release records | `## v2.1.0 (unreleased)` in `CHANGELOG.md`, a 2.1.0 section in `docs/UPGRADING.md`, the table and dates in `docs/RELEASING.md` |

**Do not search and replace.** Most mentions of 2.0.0 are history and stay: "since 2.0.0", `FirstRelease` in
`HarborProtocolVersion.cs`, `RetiredSurface.cs`, migration comments, `REMOVED_IN_2.0.md`, the 2.0.0 changelog, and sample
data in tests. Go through `git grep "2\.0\.0"` and decide each one. `.okf/` is a generated copy and is not edited.

**The contract version goes from `2.0` to `2.1`** (`Constants.cs`, `sdk/typescript/src/contract.ts`,
`sdk/python/armada_client/contract.py`). `docs/COMPATIBILITY.md` says its minor part grows with compatible additions. Only
the major part is compared, so 2.0 and 2.1 clients and servers keep working together. The surface files keep their names
(`api-surface-2.0.json`), since they cover all of 2.x.

## Work order

- [x] **0. Branch.** From an up-to-date `main`: `git switch -c feature/v2.1.0`, commit this plan, push the branch. Work in
  `~/Code/Armada`. Any extra worktree goes in the session scratchpad, never in `~/Code`.
- [x] **1. Version.** Everything in the section above. Done when `Services.ReleaseVersion` passes, a build
  reports 2.1.0, and the remaining mentions of 2.0.0 have each been looked at.
- [x] **2. Storage.** Migration 322 in both `TableQueries.cs` lists and in `Database.SchemaSource`, models, prefix, folder
  methods, conversation columns. Done when the suites pass on SQLite and PostgreSQL.
- [x] **3. Services.** Tree rules, `ConversationFolderService`, `ConversationDeletion` with its three existing callers, the
  event, the payload copy for office members.
- [x] **4. REST, MCP, WebSocket.** Routes, tools, registries, `generate-api-surface.sh`. Done when a nested tree can be built,
  filled, rearranged and deleted with curl and with an MCP client.
- [x] **5. SDKs** and the shared TypeScript module with its tests.
- [ ] **6. Dashboard.** First everything without dragging, then dragging.
- [ ] **7. Mobile, VS Code, TUI and CLI.** Independent of each other once step 5 is done, so they can run in parallel.
- [ ] **8. Text and documents.** Translations; `EXECUTIVES.md`, `REST_API.md`, `MCP_API.md`, `WEBSOCKET_API.md`,
  `ENUMERATION.md`, `GLOSSARY.md`, `TUI.md`, `MOBILE.md`, `CLI_REFERENCE.md` (generated), the VS Code README, the Postman
  collection, `README.md`, and both changelogs.
- [ ] **9. Review.** Screenshots of each client in light and dark mode, in a scratch folder and not committed. Joel tries it.
- [ ] **10. Finish.** The last step, once everything above is done and Joel has tried it:
  1. Bring in anything new from `main`, and run the checks for the final commit.
  2. Move this file to `archive/CONVERSATION_FOLDERS_PLAN.md`, fix any link to it, commit and push.
  3. Run `build-all.sh v2.1.0` once more, so the images are the commit that gets merged.
  4. Merge `feature/v2.1.0` into `main` (fast-forward, so it is that same commit) and push.
  5. Check that `main` holds every commit of the branch, then delete `feature/v2.1.0` here and on GitHub.

Each step is committed and pushed to `feature/v2.1.0`. `main` stays at 2.0.0 until the merge.

## Test images

Joel tests on the server while the work is going on, so `build-all.sh v2.1.0` runs from `feature/v2.1.0` whenever there is
something to try, at least after steps 4, 6 and 7. Joel's go-ahead covers every run. Each run builds the Admiral, dashboard, proxy and onboarding images and
the VSIX, pushes the images to Docker Hub, and replaces both `v2.1.0` and `latest`.

- Build only from a commit that is pushed and passes its targeted tests, and tell Joel which commit it is and what to try.
- `latest` then points at unfinished work. Anyone who should stay on the release uses the tag `v2.0.0`.
- The server has to run the `v2.1.0` tag, so it needs the compose files of this branch, or the tag changed in its own.
- **Back up the server's database before the first test image.** That image applies migration 322, and going back to 2.0.0
  means restoring the backup.
- **Migration 322 is final once an image with it has been on the server.** The server records it as done and will not run it
  again, so a later correction to the tables is a new migration, 323.

## After the plan: the release

Publishing 2.1.0 follows `docs/RELEASING.md` from `main` and is not a step of this plan. Each of these waits for Joel's
word, because a published package version cannot be replaced:

1. Set the date with `set-release-date.sh 2.1.0`, then tag `v2.1.0`, which builds the installers and the GitHub release.
2. Publish: NuGet (build the dashboard before packing the CLI tool, or it ships without one), npm, PyPI, the VS Code
   Marketplace and Open VSX, the App Store and Google Play, and the Docker Hub description.
3. Record the hash of migration 322, and of any later one, in `ShippedMigrationHashes.cs`.

## Tests

Run only what covers the change, not the full set. The manual GitHub workflows in `RELEASING.md` run once, before release.

| Area | Cases that matter |
|---|---|
| Tree rules | Tree order; loops and depth refused, also when a branch is moved; missing parents shown at the top; branch totals |
| `Database.Conversations`, `Database.SchemaSource` | Place at top, middle and end; several at once; a stale rename does not undo a move; two opposite folder moves at once leave no loop, on both databases |
| Services | Limits; wrong executive; default delete takes the branch with pinned and archived ones; keeping moves contents up one level; a delete over 1000 continues; one that fails midway can be repeated |
| `E2E.Conversations` | Every route and tool; another user gets `404`; a missing `FolderId` is `400`; office members never see folder fields in a list, a detail or an event; enumerate without the new filters is unchanged |
| Guards | `Services.SourceGuards`, `Services.Idempotency`, `Services.ReleaseVersion`, `E2E.ApiContract`, `E2E.WebSocketParity`, `E2E.McpTenantIsolation`, `E2E.OpenApi`, the `Docs.` suites |
| Dashboard | `conversationFolders.test.ts` for all drop rules; list, dialog, menus, keyboard; rollback of a refused move |
| Mobile | List, action sheet, Organize mode, a server without folders; one Maestro flow |
| VS Code | Tree with one and several executives, the drop handler, commands that skip folders |
| TUI | List keys, move dialog, focus hints and focus sweep, parity |
| CLI | Path lookup with repeated names, `--yes`, `--json` |

Dragging is also tried by hand: Chrome, Safari and Firefox, Arabic, an iPhone and a tablet, VS Code, and a terminal.

## Risks

- **Deleting more than was meant**, which nesting makes easier. The dialog counts the whole branch and offers to keep it.
  There is no undo, as for conversations today.
- **Loops from moves at the same time.** One lock per person and executive, with a test, and reads that survive a loop.
- **Folder details reaching office members.** The payload copy, with a test for each path.
- **Dragging differs by platform.** Every client has another way to make the same move, and each is finished before its
  dragging starts.
- **A schema change after the first test image.** It gets a migration of its own, as described under Test images.
- **Packages published too early.** They come last and each needs Joel's word.
- **Going back to 2.0.0** needs the backup, as for every release that adds a migration.

## Not included

Shared folders, folders across executives, folder colors or icons, rules that file conversations automatically, and a
manual order for unfiled conversations.
