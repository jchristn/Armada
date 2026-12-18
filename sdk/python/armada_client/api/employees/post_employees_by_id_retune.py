from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.idempotent_replay_notice import IdempotentReplayNotice
from ...models.retune_request import RetuneRequest
from ...models.retune_result import RetuneResult
from ...types import UNSET, Unset


def _get_kwargs(
    id: str,
    *,
    body: RetuneRequest,
    idempotency_key: str | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}
    if not isinstance(idempotency_key, Unset):
        headers["Idempotency-Key"] = idempotency_key

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/employees/{id}/retune".format(
            id=quote(str(id), safe=""),
        ),
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> IdempotentReplayNotice | RetuneResult:
    if response.status_code == 200:
        response_200 = RetuneResult.from_dict(response.json())

        return response_200

    if response.status_code == 208:
        response_208 = IdempotentReplayNotice.from_dict(response.json())

        return response_208

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    body: RetuneRequest,
    idempotency_key: str | Unset = UNSET,
) -> IdempotentReplayNotice | RetuneResult:
    """Retune an employee

     Changes the definition of an employee in the classes Instructions, Skills, Duties and Routing. The
    server derives the origin: Person, PersonDirected (an agent citing the message in which a person
    accepted the diff) or SelfInitiated (an agent that must cite evidence and passes the retune guards).
    An agent never retunes itself, anyone above it or outside its subtree. With Trial it starts a trial
    or shadow run; with VesselId or FleetId it writes a project profile override. Refused: Locked,
    EvidenceRequired, TrialRequired, ShadowUnsupported, RetuneLimitReached, GuardTripped
    (RetuneInterval, RetuneOscillation).

    Args:
        id (str): Employee id (emp_) or trial id (trl_), as the path says
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (RetuneRequest):

    """

    return client.call(
        _get_kwargs(
            id=id,
            body=body,
            idempotency_key=idempotency_key,
        ),
        _parse_response,
    )


async def asyncio(
    id: str,
    *,
    client: ArmadaClient,
    body: RetuneRequest,
    idempotency_key: str | Unset = UNSET,
) -> IdempotentReplayNotice | RetuneResult:
    """Retune an employee

     Changes the definition of an employee in the classes Instructions, Skills, Duties and Routing. The
    server derives the origin: Person, PersonDirected (an agent citing the message in which a person
    accepted the diff) or SelfInitiated (an agent that must cite evidence and passes the retune guards).
    An agent never retunes itself, anyone above it or outside its subtree. With Trial it starts a trial
    or shadow run; with VesselId or FleetId it writes a project profile override. Refused: Locked,
    EvidenceRequired, TrialRequired, ShadowUnsupported, RetuneLimitReached, GuardTripped
    (RetuneInterval, RetuneOscillation).

    Args:
        id (str): Employee id (emp_) or trial id (trl_), as the path says
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (RetuneRequest):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
            idempotency_key=idempotency_key,
        ),
        _parse_response,
    )
