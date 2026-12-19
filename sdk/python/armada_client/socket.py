"""The event socket of an Admiral (/ws): events as they happen, and commands over the same connection."""

import json
import queue
import random
import ssl
import threading
import time
import uuid
from collections.abc import Iterator, Mapping
from concurrent.futures import Future
from concurrent.futures import TimeoutError as FutureTimeoutError
from dataclasses import dataclass
from types import TracebackType
from typing import Any, Protocol, Self, TypeVar, overload

from websockets.exceptions import InvalidStatus, WebSocketException
from websockets.sync.client import ClientConnection, connect

from .client import ArmadaClient
from .exceptions import (
    ArmadaApiError,
    ArmadaConnectionError,
    ArmadaTimeoutError,
    UnexpectedAnswerError,
    build_error,
    error_of,
)

RECONNECT_BASE = 2.0
RECONNECT_MAX = 30.0
RECONNECT_STABLE = 30.0
MAX_WAITING_EVENTS = 10000

# Errors of the command channel itself have no status. These are the ones REST would give.
_STATUS_OF_CODE = {
    "InvalidArgument": 400,
    "Forbidden": 403,
    "UnknownAction": 404,
    "NotFound": 404,
    "Conflict": 409,
    "Removed": 410,
    "Unavailable": 503,
}


class _Model(Protocol):
    @classmethod
    def from_dict(cls, src_dict: Mapping[str, Any]) -> Self: ...


M = TypeVar("M", bound=_Model)


@dataclass(frozen=True)
class SocketEvent:
    """
    Something that happened. A minor release of the Admiral may add types and fields, so pass over what you do not know.
    """

    type: str
    """What happened, for example "mission.changed". "status.snapshot" comes first, and again after each reconnect."""

    data: Any
    """The payload as parsed JSON, with camelCase names. Mission.from_dict(event.data) and its like read it."""

    message: str | None
    """A sentence for a person, for the types that have one."""

    timestamp: str | None
    """When it happened, in UTC."""


def reconnect_delay(attempt: int) -> float:
    """Seconds before reconnect `attempt` (from 0): from the upper half of 2, 4, 8 and so on up to 30."""
    longest = min(RECONNECT_MAX, RECONNECT_BASE * 2.0 ** max(0, min(attempt, 10)))
    return longest * random.uniform(0.5, 1.0)


class ArmadaSocket:
    """
    One connection to the Admiral, with the credential of an ArmadaClient. It reconnects on its own when the connection
    drops, and stops with an error when the Admiral no longer accepts the credential or the contract.

        with ArmadaSocket(client) as socket:
            for event in socket.events():
                print(event.type, event.data)

    Commands may be sent from any thread while another reads events.
    """

    def __init__(self, client: ArmadaClient, *, all_tenants: bool = False):
        """
        :param client: The signed-in client. Its credential is read again for every connection.
        :param all_tenants: Receive the events of every tenant. Only a global administrator can.
        """
        self._client = client
        self._all_tenants = all_tenants
        self._events: queue.Queue[SocketEvent | None] = queue.Queue(MAX_WAITING_EVENTS)
        self._pending: dict[str, Future[dict[str, Any]]] = {}
        self._lock = threading.Lock()
        self._connection: ClientConnection | None = None
        self._thread: threading.Thread | None = None
        self._stopping = threading.Event()
        self._failure: Exception | None = None
        self.reconnects = 0
        """How often the connection was opened again. Events were missed each time."""
        self.dropped_events = 0
        """Events thrown away, oldest first, because more than MAX_WAITING_EVENTS were waiting to be read."""

    @property
    def connected(self) -> bool:
        """Whether the connection is open now."""
        return self._connection is not None

    def start(self) -> None:
        """
        Connect. Does nothing when started already.

        :raises ArmadaError: The first connection failed. Later failures are retried.
        """
        if self._thread is not None:
            return
        self._stopping.clear()
        self._failure = None
        self._events = queue.Queue(MAX_WAITING_EVENTS)
        connection = self._open()
        self._thread = threading.Thread(target=self._run, args=(connection,), name="armada-socket", daemon=True)
        self._thread.start()

    def stop(self) -> None:
        """Close the connection. events() ends after the events that already arrived."""
        self._stopping.set()
        connection, thread = self._connection, self._thread
        if connection is not None:
            connection.close()
        if thread is not None and thread is not threading.current_thread():
            thread.join(timeout=10)
        self._thread = None

    def __enter__(self) -> Self:
        self.start()
        return self

    def __exit__(
        self, kind: type[BaseException] | None, error: BaseException | None, trace: TracebackType | None
    ) -> None:
        self.stop()

    def events(self, timeout: float | None = None) -> Iterator[SocketEvent]:
        """
        Events in the order they arrive, until stop() is called.

        :param timeout: End when no event came for this many seconds. None waits for ever.
        :raises ArmadaApiError: The Admiral refused the credential or the contract when the socket reconnected.
        """
        while True:
            try:
                event = self._events.get(timeout=timeout)
            except queue.Empty:
                return
            if event is None:
                # For the next reader as well: the end stays the end.
                self._put(None)
                if self._failure is not None:
                    raise self._failure
                return
            yield event

    @overload
    def command(self, action: str, reply: type[M], *, data: Any = None, timeout: float = 30.0, **fields: Any) -> M: ...

    @overload
    def command(
        self, action: str, reply: None = None, *, data: Any = None, timeout: float = 30.0, **fields: Any
    ) -> Any: ...

    def command(
        self, action: str, reply: type[M] | None = None, *, data: Any = None, timeout: float = 30.0, **fields: Any
    ) -> M | Any:
        """
        Run one act of the REST API over the socket and wait for its answer:

            socket.command("get_mission", Mission, id="msn_...")
            socket.command("list_fleets", EnumerationResultOfFleet, query={"maxResults": 25})

        docs/WEBSOCKET_API.md lists the commands with their routes.

        :param action: Name of the command.
        :param reply: The model to read the answer as: what the command's route returns. None gives the parsed JSON.
        :param data: The body of the route: a model, or a mapping.
        :param timeout: Seconds to wait for the answer.
        :param fields: The other fields of the command: id, path, query, and those a command names itself.
        :raises ArmadaApiError: The command was refused, with the status and the code its route gives.
        :raises ArmadaConnectionError: The socket is not connected, or closed before the answer came.
        :raises UnexpectedAnswerError: The answer is not a `reply`.
        """
        request_id = "cmd_" + uuid.uuid4().hex[:20]
        frame = {**fields, "Route": "command", "action": action, "requestId": request_id}
        if data is not None:
            frame["data"] = data.to_dict() if hasattr(data, "to_dict") else data
        waiting: Future[dict[str, Any]] = Future()
        with self._lock:
            connection = self._connection
            if connection is None:
                raise self._failure or ArmadaConnectionError("The socket is not connected.")
            self._pending[request_id] = waiting
        try:
            connection.send(json.dumps(frame))
            answer = waiting.result(timeout)
        except FutureTimeoutError as error:
            raise ArmadaTimeoutError(f"The command {action} was not answered in time. It may still run.") from error
        except (WebSocketException, OSError) as error:
            raise ArmadaConnectionError(f"The command {action} could not be sent: {error}") from error
        finally:
            with self._lock:
                self._pending.pop(request_id, None)
        if answer.get("type") == "command.error":
            raise _command_error(action, answer)
        result = answer.get("data")
        if reply is None or result is None:
            return result
        try:
            return reply.from_dict(result)
        except (AttributeError, KeyError, TypeError, ValueError) as error:
            status = int(answer.get("statusCode") or 200)
            raise UnexpectedAnswerError(status, json.dumps(result).encode()) from error

    # The connection

    def _open(self) -> ClientConnection:
        """Connect and subscribe."""
        self._client.ensure_contract()
        scheme, _, rest = self._client.base_url.partition("://")
        secure = scheme.lower() == "https"
        timeout = self._client.timeout
        try:
            # Entered by hand: the connection outlives this call, and _read and stop close it.
            connection = connect(
                f"{'wss' if secure else 'ws'}://{rest}/ws",
                additional_headers=self._client.credential_headers(),
                ssl=_ssl_context(self._client.verify) if secure else None,
                open_timeout=timeout,
                max_size=None,
            ).__enter__()
        except InvalidStatus as error:
            refusal = error.response
            raise error_of(
                refusal.status_code, bytes(refusal.body or b""), default="The Admiral refused the socket."
            ) from error
        except TimeoutError as error:
            raise ArmadaTimeoutError("The Admiral did not answer in time.") from error
        except (WebSocketException, OSError) as error:
            raise ArmadaConnectionError(f"The Admiral could not be reached: {error}") from error
        subscribe = {"Route": "subscribe", "AllTenants": True} if self._all_tenants else {"Route": "subscribe"}
        try:
            connection.send(json.dumps(subscribe))
        except WebSocketException as error:
            raise ArmadaConnectionError(f"The socket closed at once: {error}") from error
        with self._lock:
            self._connection = connection
        return connection

    def _run(self, connection: ClientConnection) -> None:
        current: ClientConnection | None = connection
        attempt = 0
        while not self._stopping.is_set():
            if current is not None:
                opened = time.monotonic()
                self._read(current)
                current = None
                # A connection that is closed soon after it opened does not bring the client back faster.
                if time.monotonic() - opened >= RECONNECT_STABLE:
                    attempt = 0
            if self._stopping.wait(reconnect_delay(attempt)):
                break
            attempt += 1
            try:
                current = self._open()
                self.reconnects += 1
            except ArmadaApiError as error:
                # A refusal stays one, whereas an Admiral that restarts answers with 5xx, and a busy one with 429.
                if error.status >= 500 or error.status == 429:
                    continue
                self._failure = error
                break
            except ArmadaConnectionError:
                continue
        if current is not None:
            current.close()
            self._closed()
        self._put(None)

    def _read(self, connection: ClientConnection) -> None:
        """Hand on messages until the connection closes."""
        try:
            for text in connection:
                try:
                    message = json.loads(text)
                except ValueError:
                    continue
                if isinstance(message, dict):
                    self._hand_on(message)
        except (WebSocketException, OSError):
            pass
        finally:
            connection.close()
            self._closed()

    def _hand_on(self, message: dict[str, Any]) -> None:
        kind = str(message.get("type") or "")
        if kind in ("command.result", "command.error"):
            with self._lock:
                waiting = self._pending.pop(str(message.get("requestId")), None)
            if waiting is not None:
                waiting.set_result(message)
            return
        self._put(SocketEvent(kind, message.get("data"), message.get("message"), message.get("timestamp")))

    def _closed(self) -> None:
        with self._lock:
            self._connection = None
            pending, self._pending = self._pending, {}
        for waiting in pending.values():
            waiting.set_exception(
                ArmadaConnectionError("The socket closed before the command was answered. It may have run.")
            )

    def _put(self, event: SocketEvent | None) -> None:
        while True:
            try:
                self._events.put_nowait(event)
                return
            except queue.Full:
                try:
                    self._events.get_nowait()
                    self.dropped_events += 1
                except queue.Empty:
                    pass


def _ssl_context(verify: bool | ssl.SSLContext) -> ssl.SSLContext:
    if isinstance(verify, ssl.SSLContext):
        return verify
    context = ssl.create_default_context()
    if not verify:
        context.check_hostname = False
        context.verify_mode = ssl.CERT_NONE
    return context


def _command_error(action: str, answer: Mapping[str, Any]) -> ArmadaApiError:
    code = answer.get("code")
    data = answer.get("data")
    # Over the socket the fields of the detail are camelCase. The error has the names REST gives them.
    detail = {name[:1].upper() + name[1:]: value for name, value in data.items()} if isinstance(data, Mapping) else None
    return build_error(
        str(answer.get("error") or f"The command {action} failed."),
        int(answer.get("statusCode") or _STATUS_OF_CODE.get(str(code), 500)),
        category=str(code) if code else None,
        data=detail,
        body=dict(answer),
    )
