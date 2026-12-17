from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.objective import Objective
from ...models.objective_upsert_request import ObjectiveUpsertRequest


def _get_kwargs(
    id: str,
    *,
    body: ObjectiveUpsertRequest,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "put",
        "url": "/api/v1/objectives/{id}".format(
            id=quote(str(id), safe=""),
        ),
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> Objective:
    if response.status_code == 200:
        response_200 = Objective.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    body: ObjectiveUpsertRequest,
) -> Objective:
    """Update an objective

     Updates scope, acceptance criteria, linked entities, and current status for an objective.

    Args:
        id (str): Objective ID (obj_ prefix)
        body (ObjectiveUpsertRequest):

    """

    return client.call(
        _get_kwargs(
            id=id,
            body=body,
        ),
        _parse_response,
    )


async def asyncio(
    id: str,
    *,
    client: ArmadaClient,
    body: ObjectiveUpsertRequest,
) -> Objective:
    """Update an objective

     Updates scope, acceptance criteria, linked entities, and current status for an objective.

    Args:
        id (str): Objective ID (obj_ prefix)
        body (ObjectiveUpsertRequest):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
        ),
        _parse_response,
    )
