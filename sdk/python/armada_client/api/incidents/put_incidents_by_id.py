from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.incident import Incident
from ...models.incident_upsert_request import IncidentUpsertRequest


def _get_kwargs(
    id: str,
    *,
    body: IncidentUpsertRequest,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "put",
        "url": "/api/v1/incidents/{id}".format(
            id=quote(str(id), safe=""),
        ),
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> Incident:
    if response.status_code == 200:
        response_200 = Incident.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    body: IncidentUpsertRequest,
) -> Incident:
    """Update an incident

     Updates incident status, impact, root cause, recovery, and postmortem details.

    Args:
        id (str): Incident ID (inc_ prefix)
        body (IncidentUpsertRequest):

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
    body: IncidentUpsertRequest,
) -> Incident:
    """Update an incident

     Updates incident status, impact, root cause, recovery, and postmortem details.

    Args:
        id (str): Incident ID (inc_ prefix)
        body (IncidentUpsertRequest):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
        ),
        _parse_response,
    )
