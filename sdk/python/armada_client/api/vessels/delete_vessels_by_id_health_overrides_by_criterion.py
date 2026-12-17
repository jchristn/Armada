from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.vessel_health_detail import VesselHealthDetail


def _get_kwargs(
    id: str,
    criterion: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "delete",
        "url": "/api/v1/vessels/{id}/health/overrides/{criterion}".format(
            id=quote(str(id), safe=""),
            criterion=quote(str(criterion), safe=""),
        ),
    }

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
) -> VesselHealthDetail:
    """Remove a vessel health override

     Removes the manual override for one criterion and immediately recomputes the effective statuses.

    Args:
        id (str): Vessel ID (vsl_ prefix)
        criterion (str): Criterion code, for example Dependencies or Overall

    """

    return client.call(
        _get_kwargs(
            id=id,
            criterion=criterion,
        ),
        _parse_response,
    )


async def asyncio(
    id: str,
    criterion: str,
    *,
    client: ArmadaClient,
) -> VesselHealthDetail:
    """Remove a vessel health override

     Removes the manual override for one criterion and immediately recomputes the effective statuses.

    Args:
        id (str): Vessel ID (vsl_ prefix)
        criterion (str): Criterion code, for example Dependencies or Overall

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            criterion=criterion,
        ),
        _parse_response,
    )
