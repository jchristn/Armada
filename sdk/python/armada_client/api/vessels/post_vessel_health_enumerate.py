from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.enumeration_result_of_vessel_health import EnumerationResultOfVesselHealth
from ...models.vessel_health_enumerate_request import VesselHealthEnumerateRequest
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    body: VesselHealthEnumerateRequest | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/vessel-health/enumerate",
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> EnumerationResultOfVesselHealth:
    if response.status_code == 200:
        response_200 = EnumerationResultOfVesselHealth.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: VesselHealthEnumerateRequest | Unset = UNSET,
) -> EnumerationResultOfVesselHealth:
    """Enumerate vessel health

     Filtered, sorted, paged vessel health rows for the caller's tenant. Every active vessel appears,
    including never-evaluated vessels (null id, Unknown statuses). Status columns are effective
    (override-aware). Response uses the standard EnumerationResult shape (objects, continuationToken,
    totalRecords, totalMs).

    Args:
        body (VesselHealthEnumerateRequest | Unset):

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
    body: VesselHealthEnumerateRequest | Unset = UNSET,
) -> EnumerationResultOfVesselHealth:
    """Enumerate vessel health

     Filtered, sorted, paged vessel health rows for the caller's tenant. Every active vessel appears,
    including never-evaluated vessels (null id, Unknown statuses). Status columns are effective
    (override-aware). Response uses the standard EnumerationResult shape (objects, continuationToken,
    totalRecords, totalMs).

    Args:
        body (VesselHealthEnumerateRequest | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )
