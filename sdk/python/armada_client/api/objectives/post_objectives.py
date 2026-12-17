from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.objective import Objective
from ...models.objective_upsert_request import ObjectiveUpsertRequest


def _get_kwargs(
    *,
    body: ObjectiveUpsertRequest,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/objectives",
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> Objective:
    if response.status_code == 201:
        response_201 = Objective.from_dict(response.json())

        return response_201

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: ObjectiveUpsertRequest,
) -> Objective:
    """Create an objective

     Creates an internal-first objective or intake record with linked repositories, planning, releases,
    deployments, and incidents.

    Args:
        body (ObjectiveUpsertRequest):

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
    body: ObjectiveUpsertRequest,
) -> Objective:
    """Create an objective

     Creates an internal-first objective or intake record with linked repositories, planning, releases,
    deployments, and incidents.

    Args:
        body (ObjectiveUpsertRequest):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )
