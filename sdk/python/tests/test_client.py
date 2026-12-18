"""Signing in, the contract check, errors and paging, without an Admiral unless it says so."""

import asyncio
import json
from collections.abc import Callable
from datetime import datetime, timedelta, timezone
from typing import Any

import httpx2
import pytest

from armada_client import (
    ArmadaApiError,
    ArmadaClient,
    ArmadaConnectionError,
    ArmadaError,
    ArmadaTimeoutError,
    AuthenticationError,
    ContractMismatchError,
    ElevationRequiredError,
    UnexpectedAnswerError,
    iterate,
    iterate_async,
)
from armada_client.api.credentials import post_credentials, post_credentials_by_id_reveal, post_reveals_enumerate
from armada_client.api.fleets import get_fleets, post_fleets
from armada_client.api.missions import post_missions_enumerate
from armada_client.contract import CONTRACT_HEADER, CONTRACT_VERSION, compare_contract
from armada_client.models import (
    Credential,
    CredentialIssueRequest,
    EnumerationQuery,
    ErrorCode,
    Fleet,
    FleetInput,
    Mission,
    MissionStatusEnum,
    RevealRequest,
)
from armada_client.wire import camel_name, query_text, utc_text

from .conftest import EMAIL, PASSWORD, Admiral

HEALTH = "/api/v1/status/health"
Reply = tuple[int, Any]


class FakeAdmiral:
    """Answers the health route with one reply and every other with another, and records the requests."""

    def __init__(
        self, contract: str | None = CONTRACT_VERSION, other: Reply | Callable[[httpx2.Request], Reply] = (200, {})
    ):
        self.health: Reply = (200, healthy(contract))
        self.other = other
        self.requests: list[httpx2.Request] = []
        self.client = self.connect()

    def connect(self, **options: Any) -> ArmadaClient:
        transport = httpx2.MockTransport(self.answer)
        return ArmadaClient("http://a.invalid", transport=transport, async_transport=transport, **options)

    def answer(self, request: httpx2.Request) -> httpx2.Response:
        self.requests.append(request)
        reply = self.health if request.url.path == HEALTH else self.other
        status, body = reply(request) if callable(reply) else reply
        return httpx2.Response(status, json=body, headers={"Retry-After": "7"} if status == 429 else {})

    @property
    def paths(self) -> list[str]:
        return [request.url.path for request in self.requests]


def healthy(contract: str | None) -> dict[str, Any]:
    return {"Status": "healthy", "Version": "9.9.9", **({"ContractVersion": contract} if contract else {})}


def page(numbers: list[int], number: int = 1, size: int = 2, total: int | None = None) -> dict[str, Any]:
    records = [{**Fleet.from_dict(FLEET).to_dict(), "Id": f"flt_{n}"} for n in numbers]
    total = len(numbers) if total is None else total
    return {
        "Success": True,
        **({"ContinuationToken": str(number + 1)} if number * size < total else {}),
        "TotalRecords": total,
        "Objects": records,
        "TotalMs": 1.0,
    }


FLEET = {
    "Id": "flt_1",
    "Name": "f",
    "Active": True,
    "CreatedUtc": "2026-01-02T03:04:05Z",
    "LastUpdateUtc": "2026-01-02T03:04:05Z",
}


# The contract


def test_compare_contract() -> None:
    assert compare_contract("2.0") is None
    assert compare_contract("2.7") is None
    older, newer = compare_contract("1.0", "1.8.0"), compare_contract("3.1")
    none, strange = compare_contract(None), compare_contract("2x")
    assert older and newer and none and strange
    assert (older.side, older.server_contract, older.server_version) == ("admiral", "1.0", "1.8.0")
    assert older.message.endswith("Update the Admiral.")
    assert newer.side == "client" and newer.message.endswith("Update this client.")
    assert (none.side, none.server_contract) == ("admiral", None)
    assert strange.side == "unknown"


def test_the_contract_is_read_once_and_sent_always() -> None:
    admiral = FakeAdmiral(other=(200, page([])))
    client = admiral.connect(headers={CONTRACT_HEADER: "1.0", "X-Extra": "kept"}, token="t")
    get_fleets.sync(client=client)
    get_fleets.sync(client=client)
    assert admiral.paths == [HEALTH, "/api/v1/fleets", "/api/v1/fleets"]
    for request in admiral.requests:
        assert request.headers[CONTRACT_HEADER] == CONTRACT_VERSION
        assert request.headers["X-Extra"] == "kept"
        assert request.headers["Authorization"] == "Bearer t"


@pytest.mark.parametrize(("contract", "side"), [("1.0", "admiral"), (None, "admiral"), ("3.0", "client")])
def test_another_contract_is_refused_before_the_call(contract: str | None, side: str) -> None:
    admiral = FakeAdmiral(contract, other=(200, page([])))
    for _ in range(2):
        with pytest.raises(ContractMismatchError) as caught:
            get_fleets.sync(client=admiral.client)
        error = caught.value
        assert isinstance(error, ArmadaApiError)
        assert (error.side, error.status, error.code) == (side, 0, ErrorCode.CONTRACT_MISMATCH)
        assert (error.server_contract, error.server_version) == (contract, "9.9.9")
        assert error.client_contract == CONTRACT_VERSION
    with pytest.raises(ContractMismatchError):
        asyncio.run(get_fleets.asyncio(client=admiral.client))
    assert set(admiral.paths) == {HEALTH}
    # An Admiral that was updated works without a restart of the program.
    admiral.health = (200, healthy("2.0"))
    assert get_fleets.sync(client=admiral.client).objects == []


def test_reading_the_health_is_the_check() -> None:
    admiral = FakeAdmiral(other=(200, page([])))
    admiral.client.request({"method": "get", "url": HEALTH})
    get_fleets.sync(client=admiral.client)
    assert admiral.paths.count(HEALTH) == 1
    admiral.client.reset_contract_check()
    get_fleets.sync(client=admiral.client)
    assert admiral.paths.count(HEALTH) == 2


def test_an_unreadable_health_is_not_a_mismatch() -> None:
    admiral = FakeAdmiral(other=(404, {"Message": "no such route"}))
    admiral.health = (401, {})
    for _ in range(2):
        with pytest.raises(ArmadaApiError) as caught:
            get_fleets.sync(client=admiral.client)
        assert caught.value.status == 404
    assert admiral.paths.count(HEALTH) == 2


def test_a_refusal_of_the_admiral_is_the_same_error() -> None:
    data = {"Code": "ContractMismatch", "ClientContract": "2.0", "AdmiralContract": "3.0", "Update": "Client"}
    admiral = FakeAdmiral(other=(422, {"Error": "UnprocessableEntity", "Message": "Update the client.", "Data": data}))
    with pytest.raises(ContractMismatchError, match="Update the client") as caught:
        get_fleets.sync(client=admiral.connect(check_contract=False))
    assert (caught.value.side, caught.value.status, caught.value.server_contract) == ("client", 422, "3.0")


def test_the_live_admiral_refuses_another_contract(admiral: Admiral, monkeypatch: pytest.MonkeyPatch) -> None:
    monkeypatch.setattr("armada_client.client.CONTRACT_VERSION", "1.0")
    with ArmadaClient(admiral.url, token=admiral.token, check_contract=False) as old:
        with pytest.raises(ContractMismatchError) as caught:
            get_fleets.sync(client=old)
    assert caught.value.status == 422
    assert caught.value.server_contract == CONTRACT_VERSION


# Signing in


def test_sign_in(admiral: Admiral) -> None:
    with ArmadaClient(admiral.url) as client:
        with pytest.raises(AuthenticationError):
            get_fleets.sync(client=client)
        with pytest.raises(AuthenticationError):
            client.sign_in(EMAIL, "wrong", admiral.tenant_id)
        assert client.session_token is None
        result = client.sign_in(EMAIL, PASSWORD, admiral.tenant_id)
        assert result.expires_utc and client.session_token == result.token
        get_fleets.sync(client=client)
        with pytest.raises(ElevationRequiredError) as caught:
            post_credentials.sync(client=client, body=CredentialIssueRequest(name="sdk"))
        assert caught.value.status == 403 and caught.value.code == ErrorCode.ELEVATION_REQUIRED
        client.elevate(PASSWORD)
        issued = post_credentials.sync(client=client, body=CredentialIssueRequest(name="sdk"))
        assert isinstance(issued, Credential) and issued.bearer_token
        revealed = post_credentials_by_id_reveal.sync(issued.id, client=client, body=RevealRequest(reason="SDK test"))
        assert revealed.credential_id == issued.id and revealed.bearer_token == issued.bearer_token
        record = post_reveals_enumerate.sync(client=client, body=EnumerationQuery())
        assert any(r.id == revealed.reveal_id and r.reason == "SDK test" for r in record.objects)
        client.session_token = "over"
        with pytest.raises(AuthenticationError):
            get_fleets.sync(client=client)
        client.sign_in(EMAIL, PASSWORD, admiral.tenant_id)
        get_fleets.sync(client=client)


def test_sign_in_async(admiral: Admiral) -> None:
    async def run() -> int:
        async with ArmadaClient(admiral.url) as client:
            await client.sign_in_async(EMAIL, PASSWORD, admiral.tenant_id)
            await client.elevate_async(PASSWORD)
            return (await get_fleets.asyncio(client=client)).total_records

    assert asyncio.run(run()) >= 1


# Errors


def test_errors_carry_what_the_admiral_said() -> None:
    body = {
        "Error": "Conflict",
        "StatusCode": 409,
        "Description": "d",
        "Message": "Taken.",
        "Data": {"Code": "DuplicateEntity", "ExistingId": "flt_1"},
    }
    with pytest.raises(ArmadaApiError, match="Taken") as caught:
        post_fleets.sync(client=FakeAdmiral(other=(409, body)).client, body=FleetInput(name="f"))
    error = caught.value
    assert (error.status, error.category, error.code) == (409, "Conflict", ErrorCode.DUPLICATE_ENTITY)
    assert error.data["ExistingId"] == "flt_1"
    assert error.body == body


def test_a_code_from_the_future_is_readable() -> None:
    body = {"Error": "NewCategory", "Message": "No.", "Data": {"Code": "NewReason"}}
    with pytest.raises(ArmadaApiError) as caught:
        get_fleets.sync(client=FakeAdmiral(other=(429, body)).client)
    assert caught.value.code == "NewReason"
    assert caught.value.category == "NewCategory"
    assert caught.value.retry_after == 7


def test_no_answer() -> None:
    def broken(error: Exception) -> ArmadaClient:
        def answer(request: httpx2.Request) -> httpx2.Response:
            raise error

        return ArmadaClient("http://a.invalid", transport=httpx2.MockTransport(answer))

    with pytest.raises(ArmadaTimeoutError):
        get_fleets.sync(client=broken(httpx2.ReadTimeout("slow")))
    with pytest.raises(ArmadaConnectionError) as caught:
        get_fleets.sync(client=broken(httpx2.ConnectError("down")))
    assert not isinstance(caught.value, ArmadaTimeoutError)
    assert isinstance(caught.value.__cause__, httpx2.ConnectError)
    assert isinstance(caught.value, ArmadaError)


@pytest.mark.parametrize("answer", [(206, {}), (200, {"Success": True}), (200, "<html>")])
def test_a_success_that_cannot_be_read(answer: Reply) -> None:
    with pytest.raises(UnexpectedAnswerError) as caught:
        get_fleets.sync(client=FakeAdmiral(other=answer).client)
    assert caught.value.status == answer[0]


# Types


def test_names_of_both_transports_read_the_same() -> None:
    assert [camel_name(n) for n in ("Id", "VesselId", "URLPath", "ID", "already")] == [
        "id",
        "vesselId",
        "urlPath",
        "id",
        "already",
    ]
    camel = {name[0].lower() + name[1:]: value for name, value in FLEET.items()}
    assert Fleet.from_dict(camel) == Fleet.from_dict(FLEET)
    assert Fleet.from_dict({**FLEET, "Later": 1}).additional_properties == {"Later": 1}


def test_times_and_queries_are_written_as_the_admiral_reads_them() -> None:
    zone = timezone(timedelta(hours=2))
    assert utc_text(datetime(2026, 1, 2, 3, 4, 5, tzinfo=zone)) == "2026-01-02T01:04:05Z"
    assert utc_text(datetime(2026, 1, 2)) == utc_text(datetime(2026, 1, 2).astimezone())
    assert Fleet.from_dict(FLEET).to_dict()["CreatedUtc"] == FLEET["CreatedUtc"]
    precise = {**FLEET, "CreatedUtc": "2026-01-02T03:04:05.1234567Z"}
    assert Fleet.from_dict(precise).created_utc.microsecond == 123456
    assert query_text({"q": "a b+c/d", "on": True, "n": 2}) == "q=a%20b%2Bc%2Fd&on=true&n=2"


def test_an_enum_value_from_the_future_is_readable() -> None:
    status = MissionStatusEnum("Napping")
    assert status == "Napping" and str(status) == "Napping" and status.value == "Napping"
    assert json.dumps(status) == '"Napping"'
    assert MissionStatusEnum("InProgress") is MissionStatusEnum.IN_PROGRESS


# Paging


def pages_of(*pages: dict[str, Any]) -> FakeAdmiral:
    def answer(request: httpx2.Request) -> Reply:
        token = request.url.params.get("continuationToken")
        if token is None and request.content:
            token = json.loads(request.content).get("ContinuationToken")
        return 200, pages[int(token or 1) - 1]

    return FakeAdmiral(other=answer)


def test_iterate_reads_every_page_and_no_record_twice() -> None:
    admiral = pages_of(page([1, 2], 1, total=5), page([2, 3], 2, total=5), page([4], 3, total=5))
    assert [f.id for f in iterate(get_fleets.sync, client=admiral.client)] == ["flt_1", "flt_2", "flt_3", "flt_4"]
    assert admiral.paths.count("/api/v1/fleets") == 3

    async def read() -> list[str]:
        return [f.id async for f in iterate_async(get_fleets.asyncio, client=admiral.client, max_results=2)]

    assert asyncio.run(read()) == ["flt_1", "flt_2", "flt_3", "flt_4"]


def test_iterate_reads_a_page_only_when_it_is_needed() -> None:
    admiral = pages_of(page([1, 2], 1, total=4), page([3, 4], 2, total=4))
    records = iterate(get_fleets.sync, client=admiral.client)
    next(records)
    next(records)
    assert admiral.paths.count("/api/v1/fleets") == 1


def test_iterate_leaves_the_query_of_the_caller_alone() -> None:
    admiral = pages_of({**page([]), "Objects": []})
    query = EnumerationQuery(status="Failed", skip=9)
    missions: list[Mission] = list(
        iterate(post_missions_enumerate.sync, client=admiral.client, body=query, max_results=5)
    )
    assert missions == []
    assert json.loads(admiral.requests[-1].content) == {"Status": "Failed", "MaxResults": 5}
    assert query.skip == 9


def test_iterate_live(client: ArmadaClient) -> None:
    for number in range(5):
        post_fleets.sync(client=client, body=FleetInput(name=f"sdk-page-{number}"))
    names = [fleet.name for fleet in iterate(get_fleets.sync, client=client, max_results=2)]
    assert len([name for name in names if name.startswith("sdk-page-")]) == 5
    assert len(names) == get_fleets.sync(client=client).total_records
