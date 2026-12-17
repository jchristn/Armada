from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.enumeration_result_of_objective import EnumerationResultOfObjective
from ...models.objective_query import ObjectiveQuery
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    body: ObjectiveQuery | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/backlog/enumerate",
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> EnumerationResultOfObjective:
    if response.status_code == 200:
        response_200 = EnumerationResultOfObjective.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: ObjectiveQuery | Unset = UNSET,
) -> EnumerationResultOfObjective:
    """Enumerate backlog items

     One page of backlog items, paged in the database (most recently updated first, id as the tie-break;
    maxResults 1 to 1000, default 50), from a JSON body and optional querystring overrides.

    Args:
        body (ObjectiveQuery | Unset):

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
    body: ObjectiveQuery | Unset = UNSET,
) -> EnumerationResultOfObjective:
    """Enumerate backlog items

     One page of backlog items, paged in the database (most recently updated first, id as the tie-break;
    maxResults 1 to 1000, default 50), from a JSON body and optional querystring overrides.

    Args:
        body (ObjectiveQuery | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )
