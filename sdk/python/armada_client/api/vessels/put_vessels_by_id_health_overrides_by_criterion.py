from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.vessel_health_detail import VesselHealthDetail
from ...models.vessel_health_override_request import VesselHealthOverrideRequest


def _get_kwargs(
    id: str,
    criterion: str,
    *,
    body: VesselHealthOverrideRequest,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "put",
        "url": "/api/v1/vessels/{id}/health/overrides/{criterion}".format(
            id=quote(str(id), safe=""),
            criterion=quote(str(criterion), safe=""),
        ),
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> VesselHealthDetail:
    if response.status_code == 200:
        response_200 = VesselHealthDetail.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    criterion: str,
    *,
    client: ArmadaClient,
    body: VesselHealthOverrideRequest,
) -> VesselHealthDetail:
    """Set a vessel health override

     Sets a manual status (with an optional note) for one criterion, or for Overall, and immediately
    recomputes the effective statuses from stored findings.

    Args:
        id (str): Vessel ID (vsl_ prefix)
        criterion (str): Criterion code, for example Dependencies or Overall
        body (VesselHealthOverrideRequest):

    """

    return client.call(
        _get_kwargs(
            id=id,
            criterion=criterion,
            body=body,
        ),
        _parse_response,
    )


async def asyncio(
    id: str,
    criterion: str,
    *,
    client: ArmadaClient,
    body: VesselHealthOverrideRequest,
) -> VesselHealthDetail:
    """Set a vessel health override

     Sets a manual status (with an optional note) for one criterion, or for Overall, and immediately
    recomputes the effective statuses from stored findings.

    Args:
        id (str): Vessel ID (vsl_ prefix)
        criterion (str): Criterion code, for example Dependencies or Overall
        body (VesselHealthOverrideRequest):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            criterion=criterion,
            body=body,
        ),
        _parse_response,
    )
