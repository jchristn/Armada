"""The A2A conformance checklist of Armada, with the A2A project's own Python SDK (a2a-sdk) as the client.

E2E.A2AConformance runs the same list with Voltaic, which is also the library behind Armada's server. This client shares no
code with it. Each check runs over both bindings. Run it through run.sh, which installs the SDK; see docs/A2A_API.md.
"""

import asyncio
import hashlib
import hmac
import http.server
import importlib.metadata
import json
import sys
import threading
import time
import traceback
import uuid

import httpx
import jwt
from a2a.client.card_resolver import A2ACardResolver
from a2a.client.client import ClientConfig
from a2a.client.client_factory import ClientFactory
from a2a.types import a2a_pb2 as a2a
from a2a.utils import errors

from admiral import Admiral

BINDINGS = ["JSONRPC", "HTTP+JSON"]
FINAL = {a2a.TASK_STATE_COMPLETED, a2a.TASK_STATE_FAILED, a2a.TASK_STATE_CANCELED, a2a.TASK_STATE_REJECTED}
TIMEOUT = 60


def ask(text, **message):
    parts = [a2a.Part(text=text)]
    return a2a.SendMessageRequest(message=a2a.Message(message_id=uuid.uuid4().hex, role=a2a.ROLE_USER, parts=parts, **message))


def state_name(state):
    return a2a.TaskState.Name(state)


def check(condition, message):
    if not condition:
        raise AssertionError(message)


def canonical(card):
    """RFC 8785 of the card as section 8.4.1 asks. Enough for Armada's card: ASCII keys and no numbers."""
    card = json.loads(json.dumps(card))
    for requirement in card.get("securityRequirements", []):
        for scopes in requirement["schemes"].values():
            if not scopes.get("list"):
                scopes.pop("list", None)
    return json.dumps(card, sort_keys=True, separators=(",", ":"), ensure_ascii=False)


class Hook(http.server.ThreadingHTTPServer):
    """A webhook that keeps what it was sent and refuses the first delivery, so a retry is seen too."""

    def __init__(self):
        super().__init__(("127.0.0.1", 0), HookHandler)
        self.received = []
        self.url = "http://127.0.0.1:%d/hook" % self.server_address[1]
        threading.Thread(target=self.serve_forever, daemon=True).start()


class HookHandler(http.server.BaseHTTPRequestHandler):
    def do_POST(self):
        body = self.rfile.read(int(self.headers.get("Content-Length", "0")))
        self.server.received.append((dict(self.headers), body))
        self.send_response(500 if len(self.server.received) == 1 else 200)
        self.send_header("Content-Length", "0")
        self.end_headers()

    def log_message(self, *_):
        pass


class Checklist:
    def __init__(self, info, binding):
        self.info = info
        self.binding = binding
        self._clients = []

    def http(self, token):
        headers = {"Authorization": "Bearer " + token} if token else {}
        client = httpx.AsyncClient(headers=headers, timeout=TIMEOUT)
        self._clients.append(client)
        return client

    async def card(self, token, verifier=None):
        return await A2ACardResolver(self.http(token), self.info["AgentUrl"]).get_agent_card(signature_verifier=verifier)

    async def client(self, token=None, streaming=False):
        token = token or self.info["AdminToken"]
        config = ClientConfig(streaming=streaming, httpx_client=self.http(token), supported_protocol_bindings=[self.binding])
        return ClientFactory(config).create(await self.card(token))

    async def close(self):
        for client in self._clients:
            await client.aclose()

    async def send(self, client, request):
        async for item in client.send_message(request):
            check(item.HasField("task"), "the answer is a task")
            return item.task
        raise AssertionError("no answer")

    async def wait(self, client, task_id, *states):
        deadline = time.monotonic() + TIMEOUT
        while True:
            task = await client.get_task(a2a.GetTaskRequest(id=task_id))
            if task.status.state in states:
                return task
            check(time.monotonic() < deadline and task.status.state not in FINAL, "the task is " + state_name(task.status.state) + ", expected " + ", ".join(map(state_name, states)))
            await asyncio.sleep(0.1)

    async def refused(self, kind, call, armada_code=None):
        try:
            await call
        except kind as error:
            if armada_code:
                check((error.data or {}).get("armadaCode") == armada_code, "the SDK reads armadaCode " + armada_code + ", got " + repr(error))
            return error
        raise AssertionError("expected " + kind.__name__)

    async def manage(self, method, path, body=None):
        headers = {"X-Token": self.info["AdminSession"], self.info["ElevationHeader"]: self.info["AdminElevation"]}
        async with httpx.AsyncClient(headers=headers, timeout=TIMEOUT) as client:
            response = await client.request(method, self.info["BaseUrl"] + path, json=body)
        check(response.status_code < 300, method + " " + path + " answered " + str(response.status_code) + ": " + response.text[:300])
        return response.json()

    # The checks.

    async def check_card_shape(self):
        """The card names both bindings at protocol 1.0, the bearer scheme and what the agent can do."""
        card = await self.card(self.info["AdminToken"])
        check([i.protocol_binding for i in card.supported_interfaces] == BINDINGS, "both bindings")
        check(all(i.protocol_version == "1.0" for i in card.supported_interfaces), "protocol 1.0")
        check(card.security_schemes["bearer"].http_auth_security_scheme.scheme == "Bearer", "bearer scheme")
        check(card.capabilities.streaming and card.capabilities.push_notifications and card.capabilities.extended_agent_card, "capabilities")

    async def check_card_signature(self):
        """The signature verifies with the key set over the card's canonical form; a changed card does not.

        The SDK's own verifier is not used: 1.4.1 leaves out every empty value of the card, the empty scope list of
        securityRequirements among them with the scheme's name, where the specification (8.4.1) keeps what is required.
        """
        async with httpx.AsyncClient() as anonymous:
            keys = (await anonymous.get(self.info["TenantUrl"] + "/.well-known/jwks.json")).json()["keys"]
        card = (await self.http(self.info["AdminToken"]).get(self.info["AgentUrl"] + "/.well-known/agent-card.json")).json()
        signature = card.pop("signatures")[0]
        header = jwt.utils.base64url_decode(signature["protected"])
        key = jwt.PyJWK(next(key for key in keys if key["kid"] == json.loads(header)["kid"]))

        def verifies(value):
            payload = jwt.utils.base64url_encode(canonical(value).encode()).decode()
            return key.Algorithm.verify((signature["protected"] + "." + payload).encode(), key.key, jwt.utils.base64url_decode(signature["signature"]))

        check(verifies(card), "the signature verifies")
        check(not verifies({**card, "description": card["description"] + " Changed."}), "a changed card does not")

    async def check_extended_card(self):
        """GetExtendedAgentCard answers an authenticated caller."""
        client = await self.client()
        card = await client.get_extended_agent_card(a2a.GetExtendedAgentCardRequest())
        check(card.name == (await self.card(self.info["AdminToken"])).name, "the same agent")

    async def check_authentication(self):
        """No credential and a bad one are refused with 401, for the card and for every method."""
        for token in (None, "arm_not_a_token"):
            response = await self.http(token).get(self.info["AgentUrl"] + "/.well-known/agent-card.json")
            check(response.status_code == 401 and "Bearer" in response.headers.get("WWW-Authenticate", ""), "the card answers 401 with a challenge")
            config = ClientConfig(streaming=False, httpx_client=self.http(token), supported_protocol_bindings=[self.binding])
            client = ClientFactory(config).create(await self.card(self.info["AdminToken"]))
            try:
                await self.send(client, ask("Let me in"))
            except Exception as error:
                check("401" in str(error) or "credential" in str(error), "the refusal says why: " + repr(error))
            else:
                raise AssertionError("a task without a good credential")

    async def check_send(self):
        """SendMessage waits for the answer, which is the task's artifact; its history holds the question."""
        client = await self.client()
        task = await self.send(client, ask("[[say Forty-two.]]"))
        check(task.status.state == a2a.TASK_STATE_COMPLETED, "completed, is " + state_name(task.status.state))
        check(task.artifacts[0].parts[0].text == "Forty-two.", "the answer is the artifact")
        check(any(m.role == a2a.ROLE_USER for m in task.history), "the question is in the history")
        again = await self.send(client, ask("[[say Again.]]", context_id=task.context_id))
        check(again.context_id == task.context_id and again.id != task.id, "the same context, another task")

    async def check_repeated_message(self):
        """A repeated message id returns the task it made."""
        client = await self.client()
        request = ask("[[say Once.]]")
        check((await self.send(client, request)).id == (await self.send(client, request)).id, "the same task")

    async def check_get(self):
        """GetTask reads a task back, with as much history as asked for."""
        client = await self.client()
        sent = await self.send(client, ask("[[say Read me.]]"))
        task = await client.get_task(a2a.GetTaskRequest(id=sent.id))
        check(task.id == sent.id and task.artifacts[0].parts[0].text == "Read me.", "the task")
        none = await client.get_task(a2a.GetTaskRequest(id=sent.id, history_length=0))
        check(len(none.history) == 0, "historyLength 0")
        one = await client.get_task(a2a.GetTaskRequest(id=sent.id, history_length=1))
        check(len(one.history) == 1 and one.history[0].role == a2a.ROLE_AGENT, "historyLength 1 is the latest message")

    async def check_list(self):
        """ListTasks pages through a context's tasks, newest first, filters by state, and shows only the caller's."""
        client = await self.client()
        first = await self.send(client, ask("[[say One.]]"))
        ids = [first.id]
        for number in ("Two.", "Three."):
            ids.append((await self.send(client, ask("[[say " + number + "]]", context_id=first.context_id))).id)
        seen, token = [], ""
        while True:
            page = await client.list_tasks(a2a.ListTasksRequest(context_id=first.context_id, page_size=2, page_token=token))
            check(page.total_size == 3 and len(page.tasks) <= 2, "total and page size")
            check(all(len(task.artifacts) == 0 for task in page.tasks), "artifacts only when asked for")
            seen += [task.id for task in page.tasks]
            token = page.next_page_token
            if not token:
                break
        check(seen == list(reversed(ids)), "every task once, newest first")
        full = await client.list_tasks(a2a.ListTasksRequest(context_id=first.context_id, include_artifacts=True, status=a2a.TASK_STATE_COMPLETED))
        check(len(full.tasks) == 3 and all(len(task.artifacts) == 1 for task in full.tasks), "with artifacts, by state")
        working = await client.list_tasks(a2a.ListTasksRequest(context_id=first.context_id, status=a2a.TASK_STATE_WORKING))
        check(len(working.tasks) == 0, "none is working")
        other = await (await self.client(self.info["OutsiderToken"])).list_tasks(a2a.ListTasksRequest(context_id=first.context_id))
        check(len(other.tasks) == 0, "another caller sees none of them")

    async def check_stream(self):
        """SendStreamingMessage starts with the task, then works, brings the artifact and completes."""
        client = await self.client(streaming=True)
        items = [item async for item in client.send_message(ask("[[say Streamed.]]"))]
        check(items[0].HasField("task"), "the first event is the task, is " + str(items[0].WhichOneof("payload")))
        states = [i.status_update.status.state for i in items if i.HasField("status_update")]
        check(a2a.TASK_STATE_WORKING in states and states[-1] == a2a.TASK_STATE_COMPLETED, "states " + ", ".join(map(state_name, states)))
        text = "".join(p.text for i in items if i.HasField("artifact_update") for p in i.artifact_update.artifact.parts)
        check(text == "Streamed.", "the artifact, is " + repr(text))

    async def check_subscribe(self):
        """SubscribeToTask starts with the task as it is and follows it to its end; an ended task cannot be subscribed to."""
        client, streaming = await self.client(), await self.client(streaming=True)
        request = ask("[[wait 2]]")
        request.configuration.return_immediately = True
        task = await self.send(client, request)
        check(task.status.state not in FINAL, "returnImmediately does not wait")
        items = [item async for item in streaming.subscribe(a2a.SubscribeToTaskRequest(id=task.id))]
        check(items[0].HasField("task"), "the first event is the task")
        check(items[-1].status_update.status.state == a2a.TASK_STATE_COMPLETED, "the last event is the end")

        async def late():
            return [item async for item in streaming.subscribe(a2a.SubscribeToTaskRequest(id=task.id))]

        await self.refused(errors.UnsupportedOperationError, late())

    async def check_cancel(self):
        """CancelTask cancels a working task; a second cancel is TaskNotCancelable; another caller finds no task."""
        client = await self.client()
        request = ask("[[wait 120]]")
        request.configuration.return_immediately = True
        task = await self.send(client, request)
        await self.wait(client, task.id, a2a.TASK_STATE_WORKING)
        stranger = await self.client(self.info["OutsiderToken"])
        await self.refused(errors.TaskNotFoundError, stranger.cancel_task(a2a.CancelTaskRequest(id=task.id)))
        canceled = await client.cancel_task(a2a.CancelTaskRequest(id=task.id))
        check(canceled.status.state == a2a.TASK_STATE_CANCELED, "canceled")
        await self.refused(errors.TaskNotCancelableError, client.cancel_task(a2a.CancelTaskRequest(id=task.id)))

    async def check_push(self):
        """A webhook is set, read, listed and deleted; deliveries are signed, retried, and carry the end of the task."""
        client = await self.client()
        hook = Hook()
        request = ask("[[wait 1]]")
        request.configuration.return_immediately = True
        request.configuration.task_push_notification_config.CopyFrom(a2a.TaskPushNotificationConfig(url=hook.url, token="hook-secret"))
        task = await self.send(client, request)
        listed = await client.list_task_push_notification_configs(a2a.ListTaskPushNotificationConfigsRequest(task_id=task.id))
        check([c.url for c in listed.configs] == [hook.url], "the configuration sent with the message is listed")
        second = await client.create_task_push_notification_config(a2a.TaskPushNotificationConfig(task_id=task.id, url=hook.url + "/second", token="other"))
        check(second.id and second.task_id == task.id, "a created configuration has an id")
        read = await client.get_task_push_notification_config(a2a.GetTaskPushNotificationConfigRequest(task_id=task.id, id=second.id))
        check(read.url == second.url, "read back")
        await client.delete_task_push_notification_config(a2a.DeleteTaskPushNotificationConfigRequest(task_id=task.id, id=second.id))
        left = await client.list_task_push_notification_configs(a2a.ListTaskPushNotificationConfigsRequest(task_id=task.id))
        check(len(left.configs) == 1, "deleted")
        deadline = time.monotonic() + TIMEOUT
        while not any(b"TASK_STATE_COMPLETED" in body for _, body in hook.received[1:]):
            check(time.monotonic() < deadline, "the end of the task is pushed")
            await asyncio.sleep(0.1)
        hook.shutdown()
        for headers, body in hook.received:
            stamp = headers["X-Armada-Signature"].split(",")[0][2:]
            expected = hmac.new(b"hook-secret", stamp.encode() + b"." + body, hashlib.sha256).hexdigest()
            check(headers["X-Armada-Signature"] == "t=" + stamp + ",v1=" + expected, "the delivery is signed")
            from google.protobuf import json_format
            json_format.Parse(body, a2a.StreamResponse())
        blocked = a2a.TaskPushNotificationConfig(task_id=task.id, url="http://169.254.169.254/latest/")
        await self.refused(errors.InvalidParamsError, client.create_task_push_notification_config(blocked))

    async def check_input_required(self):
        """A proposal the caller may decide is input-required; the answer resumes the same task to its end."""
        client = await self.client()
        task = await self.send(client, ask("[[propose " + uuid.uuid4().hex + "]]"))
        check(task.status.state == a2a.TASK_STATE_INPUT_REQUIRED, "input-required, is " + state_name(task.status.state))
        check("approve or deny" in task.status.message.parts[0].text, "it says what to answer")
        done = await self.send(client, ask("deny", task_id=task.id, context_id=task.context_id))
        check(done.id == task.id, "the same task")
        await self.wait(client, task.id, a2a.TASK_STATE_COMPLETED)

    async def check_auth_required(self):
        """A proposal only the employee's people decide is auth-required: the caller cannot approve it, a person can."""
        client = await self.client(self.info["OutsiderToken"])
        task = await self.send(client, ask("[[propose " + uuid.uuid4().hex + "]]"))
        check(task.status.state == a2a.TASK_STATE_AUTH_REQUIRED, "auth-required, is " + state_name(task.status.state))
        still = await self.send(client, ask("approve", task_id=task.id, context_id=task.context_id))
        check(still.status.state == a2a.TASK_STATE_AUTH_REQUIRED, "the caller cannot approve")
        rows = await self.manage("POST", "/api/v1/agent-tasks/enumerate", {"MaxResults": 100})
        record = next(row for row in rows["Objects"] if row["State"] == "AuthRequired")
        waiting = await self.manage("POST", "/api/v1/conversations/" + record["ConversationId"] + "/proposals/enumerate", {})
        proposal = next(row for row in waiting["Objects"] if row["Status"] == "Pending")
        await self.manage("POST", "/api/v1/conversations/" + record["ConversationId"] + "/proposals/" + proposal["Id"] + "/deny", {})
        await self.wait(client, task.id, a2a.TASK_STATE_COMPLETED)

    async def check_errors(self):
        """Every refusal is the A2A error the SDK knows, and work that the employee has no duty for is rejected with Armada's code."""
        client = await self.client()
        await self.refused(errors.TaskNotFoundError, client.get_task(a2a.GetTaskRequest(id="nope")))
        await self.refused(errors.TaskNotFoundError, client.cancel_task(a2a.CancelTaskRequest(id="nope")))
        await self.refused(errors.InvalidParamsError, client.get_task(a2a.GetTaskRequest(id="")) if self.binding == "JSONRPC" else self.send(client, a2a.SendMessageRequest()))
        done = await self.send(client, ask("[[say Over.]]"))
        await self.refused(errors.UnsupportedOperationError, self.send(client, ask("More", task_id=done.id, context_id=done.context_id)))
        # The exposed employee is the default organization's root executive, which has no duty that works on a vessel.
        work = ask("Change the code")
        work.message.metadata.update({"vesselId": "vsl_nowhere"})
        task = await self.send(client, work)
        check(task.status.state == a2a.TASK_STATE_REJECTED, "rejected, is " + state_name(task.status.state))
        check(task.status.message.metadata["armadaCode"] == "NoFittingDuty", "with the code")
        check("vessel" in task.status.message.parts[0].text, "the message says what is wrong")

    async def check_rejected(self):
        """A frozen employee keeps its card and rejects a task with the reason and Armada's code."""
        freeze = await self.manage("POST", "/api/v1/freezes", {"scope": "Employee", "scopeId": self.info["EmployeeId"], "reason": "interop"})
        try:
            client = await self.client()
            task = await self.send(client, ask("Anything"))
            check(task.status.state == a2a.TASK_STATE_REJECTED, "rejected, is " + state_name(task.status.state))
            check(task.status.message.metadata["armadaCode"] == "Frozen", "with the code")
        finally:
            await self.manage("POST", "/api/v1/freezes/" + freeze["Freeze"]["Id"] + "/release", {"reason": "over"})

    async def check_peer(self):
        """A registered peer's credential reaches the employee of its scope."""
        client = await self.client(self.info["PeerToken"])
        task = await self.send(client, ask("[[say Hello, peer.]]"))
        check(task.status.state == a2a.TASK_STATE_COMPLETED and task.artifacts[0].parts[0].text == "Hello, peer.", "answered")


async def first_answer(info):
    """What the Python example of docs/A2A_API.md does, timed from the card to the answer."""
    started = time.monotonic()
    async with httpx.AsyncClient(headers={"Authorization": "Bearer " + info["AdminToken"]}, timeout=TIMEOUT) as http_client:
        client = await ClientFactory(ClientConfig(httpx_client=http_client)).create_from_url(info["AgentUrl"])
        async for item in client.send_message(ask("Is the retry change safe?")):
            if item.HasField("artifact_update"):
                return time.monotonic() - started, item.artifact_update.artifact.parts[0].text
    raise AssertionError("no answer")


async def run(info, only):
    names = [name for name in vars(Checklist) if name.startswith("check_") and (not only or name[6:] in only)]
    results = {}
    for binding in BINDINGS:
        for name in names:
            checklist = Checklist(info, binding)
            started = time.monotonic()
            try:
                await asyncio.wait_for(getattr(checklist, name)(), 3 * TIMEOUT)
                results[(name, binding)] = None
            except Exception as error:
                where = traceback.extract_tb(error.__traceback__)[-1]
                results[(name, binding)] = type(error).__name__ + ": " + str(error) + " (" + where.name + ":" + str(where.lineno) + ")"
            finally:
                await checklist.close()
            print("%-18s %-10s %6.2f s  %s" % (name[6:], binding, time.monotonic() - started, results[(name, binding)] or "pass"), file=sys.stderr, flush=True)
    seconds, _ = await first_answer(info)
    return names, results, seconds


def main():
    only = set(sys.argv[1:])
    with Admiral() as admiral:
        names, results, seconds = asyncio.run(run(admiral.info, only))
    print("Client: a2a-sdk " + importlib.metadata.version("a2a-sdk") + " (Python), A2A 1.0")
    print("| Check | " + " | ".join(BINDINGS) + " |\n|---|---|---|")
    for name in names:
        print("| " + name[6:] + " | " + " | ".join("FAIL" if results[(name, b)] else "pass" for b in BINDINGS) + " |")
    failed = {key: value for key, value in results.items() if value}
    print("\n%d of %d checks passed. Card to first answer: %.2f s." % (len(results) - len(failed), len(results), seconds))
    for (name, binding), reason in failed.items():
        print("FAIL " + name[6:] + " over " + binding + ": " + reason)
    return 1 if failed else 0


if __name__ == "__main__":
    sys.exit(main())
