from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.employee import Employee
from ...models.executive_create_request import ExecutiveCreateRequest
from ...models.idempotent_replay_notice import IdempotentReplayNotice
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    body: ExecutiveCreateRequest,
    idempotency_key: str | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}
    if not isinstance(idempotency_key, Unset):
        headers["Idempotency-Key"] = idempotency_key

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/executives",
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> Employee | IdempotentReplayNotice:
    if response.status_code == 201:
        response_201 = Employee.from_dict(response.json())

        return response_201

    if response.status_code == 208:
        response_208 = IdempotentReplayNotice.from_dict(response.json())

        return response_208

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: ExecutiveCreateRequest,
    idempotency_key: str | Unset = UNSET,
) -> Employee | IdempotentReplayNotice:
    """Create an executive

     Creates an executive with its authority, all or nothing. Only a signed-in person may, and one that
    gets authority takes a fresh elevation from every client. With no StartingPoint and no Authority it
    may do nothing without asking. StartingPoint is AskFirst (no authority), Dispatch (start work and
    choose pipelines and captains, inside Reach), RunATeam (adds Hire, Retune and Retire inside
    HeadcountLimit) or Ship (adds OpenPullRequest, or Land when ShipBy says so). A template brings a
    standing order: it is kept as a draft, or started with StartStandingOrder, and StandingOrder changes
    its fields. OwnerUserId is the caller unless an admin names somebody else. 409 with Data.Code
    TenantLimitExceeded when the plan allows no more executives or employees.

    Args:
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (ExecutiveCreateRequest):

    """

    return client.call(
        _get_kwargs(
            body=body,
            idempotency_key=idempotency_key,
        ),
        _parse_response,
    )


async def asyncio(
    *,
    client: ArmadaClient,
    body: ExecutiveCreateRequest,
    idempotency_key: str | Unset = UNSET,
) -> Employee | IdempotentReplayNotice:
    """Create an executive

     Creates an executive with its authority, all or nothing. Only a signed-in person may, and one that
    gets authority takes a fresh elevation from every client. With no StartingPoint and no Authority it
    may do nothing without asking. StartingPoint is AskFirst (no authority), Dispatch (start work and
    choose pipelines and captains, inside Reach), RunATeam (adds Hire, Retune and Retire inside
    HeadcountLimit) or Ship (adds OpenPullRequest, or Land when ShipBy says so). A template brings a
    standing order: it is kept as a draft, or started with StartStandingOrder, and StandingOrder changes
    its fields. OwnerUserId is the caller unless an admin names somebody else. 409 with Data.Code
    TenantLimitExceeded when the plan allows no more executives or employees.

    Args:
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (ExecutiveCreateRequest):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
            idempotency_key=idempotency_key,
        ),
        _parse_response,
    )
