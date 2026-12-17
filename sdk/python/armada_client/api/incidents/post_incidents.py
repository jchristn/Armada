from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.incident import Incident
from ...models.incident_upsert_request import IncidentUpsertRequest


def _get_kwargs(
    *,
    body: IncidentUpsertRequest,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/incidents",
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> Incident:
    if response.status_code == 201:
        response_201 = Incident.from_dict(response.json())

        return response_201

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: IncidentUpsertRequest,
) -> Incident:
    """Create an incident

     Creates an operational incident tied to current delivery entities.

    Args:
        body (IncidentUpsertRequest):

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
    body: IncidentUpsertRequest,
) -> Incident:
    """Create an incident

     Creates an operational incident tied to current delivery entities.

    Args:
        body (IncidentUpsertRequest):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )
