from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.enumeration_result_of_incident import EnumerationResultOfIncident
from ...models.incident_query import IncidentQuery
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    body: IncidentQuery | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/incidents/enumerate",
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> EnumerationResultOfIncident:
    if response.status_code == 200:
        response_200 = EnumerationResultOfIncident.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: IncidentQuery | Unset = UNSET,
) -> EnumerationResultOfIncident:
    """Enumerate incidents

     Paginated incident enumeration using a JSON body and optional querystring overrides.

    Args:
        body (IncidentQuery | Unset):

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
    body: IncidentQuery | Unset = UNSET,
) -> EnumerationResultOfIncident:
    """Enumerate incidents

     Paginated incident enumeration using a JSON body and optional querystring overrides.

    Args:
        body (IncidentQuery | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )
