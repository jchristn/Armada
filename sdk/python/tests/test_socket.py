"""The socket against a live Admiral, and its reconnects against a small server of the test."""

import json
import threading
from collections.abc import Iterator
from contextlib import contextmanager
from typing import Any

import pytest
from websockets.sync.server import ServerConnection, serve

from armada_client import (
    ArmadaApiError,
    ArmadaClient,
    ArmadaConnectionError,
    ArmadaSocket,
    AuthenticationError,
    ContractMismatchError,
    socket,
)
from armada_client.api.fleets import post_fleets
from armada_client.contract import CONTRACT_HEADER, CONTRACT_VERSION
from armada_client.models import (
    ArmadaStatus,
    EnumerationResultOfFleet,
    ErrorCode,
    Fleet,
    FleetDetailResponse,
    FleetInput,
    MissionInput,
    Vessel,
)

from .conftest import Admiral


def test_commands_use_the_types_of_the_rest_calls(client: ArmadaClient) -> None:
    fleet = post_fleets.sync(client=client, body=FleetInput(name="sdk-socket"))
    assert isinstance(fleet, Fleet)
    with ArmadaSocket(client) as live:
        assert live.connected
        assert live.command("status", ArmadaStatus).total_captains >= 0
        page = live.command("list_fleets", EnumerationResultOfFleet, query={"maxResults": 500})
        assert fleet.id in [one.id for one in page.objects]
        read = live.command("get_fleet", FleetDetailResponse, id=fleet.id).fleet
        assert isinstance(read, Fleet)
        assert (read.name, read.created_utc) == (fleet.name, fleet.created_utc)
        renamed = live.command("update_fleet", Fleet, id=fleet.id, data=FleetInput(name="sdk-renamed"))
        assert renamed.name == "sdk-renamed"
        assert live.command("delete_fleet", id=fleet.id) is None


def test_a_refused_command_raises_the_error_of_its_route(client: ArmadaClient) -> None:
    with ArmadaSocket(client) as live:
        with pytest.raises(ArmadaApiError) as caught:
            live.command("get_fleet", Fleet, id="flt_none")
        assert (caught.value.status, caught.value.category) == (404, "NotFound")
        with pytest.raises(ArmadaApiError) as unknown:
            live.command("no_such_command")
        assert unknown.value.status == 404


def test_events_arrive(client: ArmadaClient, vessel: Vessel) -> None:
    with ArmadaSocket(client) as live:
        events = live.events(timeout=30)
        assert next(events).type == "status.snapshot"
        mission = MissionInput(title="Watched", description="Seen on the socket.", vessel_id=vessel.id)
        live.command("create_mission", data=mission)
        seen = next(event for event in events if event.type.startswith("mission."))
        assert seen.data
        assert seen.timestamp
    assert list(live.events()) is not None
    with pytest.raises(ArmadaConnectionError):
        live.command("status")


def test_a_wrong_credential_is_refused_at_once(admiral: Admiral) -> None:
    with ArmadaClient(admiral.url, token="wrong") as stranger, pytest.raises(AuthenticationError):
        ArmadaSocket(stranger).start()


@contextmanager
def small_server(handler: Any, process_request: Any = None) -> Iterator[ArmadaClient]:
    with serve(handler, "127.0.0.1", 0, process_request=process_request) as server:
        threading.Thread(target=server.serve_forever, daemon=True).start()
        port = server.socket.getsockname()[1]
        with ArmadaClient(f"http://127.0.0.1:{port}", token="t", check_contract=False) as client:
            yield client
        server.shutdown()


@pytest.fixture(autouse=True)
def quick_reconnects(monkeypatch: pytest.MonkeyPatch) -> None:
    monkeypatch.setattr(socket, "RECONNECT_BASE", 0.01)


def test_it_reconnects_and_subscribes_again() -> None:
    headers: list[Any] = []

    def handler(connection: ServerConnection) -> None:
        assert connection.request is not None
        headers.append(connection.request.headers)
        assert json.loads(connection.recv()) == {"Route": "subscribe"}
        connection.send(json.dumps({"type": "status.snapshot", "data": {"n": len(headers)}}))
        if len(headers) > 1:
            connection.recv()

    with small_server(handler) as client, ArmadaSocket(client) as live:
        events = live.events(timeout=30)
        assert [next(events).data["n"], next(events).data["n"]] == [1, 2]
        assert live.reconnects == 1
    assert headers[0][CONTRACT_HEADER] == CONTRACT_VERSION
    assert headers[0]["Authorization"] == "Bearer t"


def test_the_pauses_grow_to_a_limit_and_differ_between_clients(monkeypatch: pytest.MonkeyPatch) -> None:
    monkeypatch.setattr(socket, "RECONNECT_BASE", 2.0)
    for attempt, longest in enumerate([2, 4, 8, 16, 30, 30, 30]):
        pauses = [socket.reconnect_delay(attempt) for _ in range(200)]
        assert longest / 2 <= min(pauses) and max(pauses) <= longest
        assert max(pauses) - min(pauses) > longest / 4


@pytest.mark.parametrize(("lasts_after", "expected"), [(30.0, [0, 1, 2, 3]), (0.0, [0, 0, 0, 0])])
def test_the_pauses_start_over_only_after_a_connection_that_lasted(
    monkeypatch: pytest.MonkeyPatch, lasts_after: float, expected: list[int]
) -> None:
    attempts: list[int] = []

    def note(attempt: int) -> float:
        attempts.append(attempt)
        return 0.01

    monkeypatch.setattr(socket, "reconnect_delay", note)
    monkeypatch.setattr(socket, "RECONNECT_STABLE", lasts_after)
    opened: list[int] = []
    settled = threading.Event()

    def handler(connection: ServerConnection) -> None:
        connection.recv()
        opened.append(1)
        if len(opened) > 4:
            settled.set()
            connection.recv()

    with small_server(handler) as client, ArmadaSocket(client):
        assert settled.wait(30)
        assert attempts == expected


def test_a_command_under_way_fails_when_the_socket_closes() -> None:
    def handler(connection: ServerConnection) -> None:
        connection.recv()
        connection.recv()

    with small_server(handler) as client, ArmadaSocket(client) as live:
        with pytest.raises(ArmadaConnectionError, match="may have run"):
            live.command("status")


@pytest.mark.parametrize(
    ("status", "data", "kind"),
    [
        (401, None, AuthenticationError),
        (422, {"Code": "ContractMismatch", "AdmiralContract": "3.0"}, ContractMismatchError),
    ],
)
def test_a_refusal_on_reconnect_ends_the_events(status: int, data: Any, kind: type[Exception]) -> None:
    opened: list[int] = []

    def refuse(connection: ServerConnection, request: Any) -> Any:
        opened.append(1)
        if len(opened) == 1:
            return None
        return connection.respond(status, json.dumps({"Message": "No.", "Data": data}))

    with small_server(lambda connection: connection.recv(), refuse) as client, ArmadaSocket(client) as live:
        with pytest.raises(kind, match=r"No\."):
            list(live.events(timeout=30))
        with pytest.raises(kind):
            live.command("status")


def test_the_oldest_events_go_first_when_nobody_reads(monkeypatch: pytest.MonkeyPatch) -> None:
    monkeypatch.setattr(socket, "MAX_WAITING_EVENTS", 3)
    sent = threading.Event()

    def handler(connection: ServerConnection) -> None:
        connection.recv()
        for number in range(6):
            connection.send(json.dumps({"type": "tick", "data": number}))
        connection.send(json.dumps({"type": "command.result", "requestId": "none"}))
        sent.set()
        connection.recv()

    with small_server(handler) as client, ArmadaSocket(client) as live:
        assert sent.wait(30)
        while live.dropped_events < 3:
            threading.Event().wait(0.01)
        assert [event.data for event in live.events(timeout=0.2)] == [3, 4, 5]


def test_error_codes_of_the_socket_read_as_those_of_rest() -> None:
    refusal = {"type": "command.error", "error": "Taken.", "code": "Conflict", "statusCode": 409}
    error = socket._command_error("create_fleet", {**refusal, "data": {"code": "DuplicateEntity", "existingId": "x"}})
    assert error.code is ErrorCode.DUPLICATE_ENTITY
    assert error.data == {"Code": "DuplicateEntity", "ExistingId": "x"}
