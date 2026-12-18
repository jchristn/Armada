from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.enumeration_result_of_guard_event import EnumerationResultOfGuardEvent
from ...models.guard_event_enumerate_request import GuardEventEnumerateRequest
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    body: GuardEventEnumerateRequest | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/guards/events/enumerate",
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> EnumerationResultOfGuardEvent:
    if response.status_code == 200:
        response_200 = EnumerationResultOfGuardEvent.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: GuardEventEnumerateRequest | Unset = UNSET,
) -> EnumerationResultOfGuardEvent:
    """Enumerate guard trips

     One page of the trips the caller may see, newest first, each with the limit, how much was used, what
    the guard did and the chain of acts that led to it. Filters: Guard, EmployeeId, LineageId,
    RootLineageId, FreezeId and the created-time range. Query string values override the body.

    Args:
        body (GuardEventEnumerateRequest | Unset):

    """

    return client.call(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )


async def asyncio(
    *,
    client: ArmadaClient,
    body: GuardEventEnumerateRequest | Unset = UNSET,
) -> EnumerationResultOfGuardEvent:
    """Enumerate guard trips

     One page of the trips the caller may see, newest first, each with the limit, how much was used, what
    the guard did and the chain of acts that led to it. Filters: Guard, EmployeeId, LineageId,
    RootLineageId, FreezeId and the created-time range. Query string values override the body.

    Args:
        body (GuardEventEnumerateRequest | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )
