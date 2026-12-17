from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.runtime_login_discovery_result import RuntimeLoginDiscoveryResult
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    harbor_id: str | Unset = UNSET,
) -> dict[str, Any]:

    params: dict[str, Any] = {}

    params["harborId"] = harbor_id

    params = {k: v for k, v in params.items() if v is not UNSET and v is not None}

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/runtime-logins/discover",
        "params": params,
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> RuntimeLoginDiscoveryResult:
    if response.status_code == 200:
        response_200 = RuntimeLoginDiscoveryResult.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    harbor_id: str | Unset = UNSET,
) -> RuntimeLoginDiscoveryResult:
    """Discover runtime logins on a host

     List login locations on the Admiral host (or the Harbor named by harborId) that Armada does not
    track yet, ready to adopt. Read-only: nothing is created or moved. 503 when this Admiral has no
    host-side login operations.

    Args:
        harbor_id (str | Unset): Harbor to inspect; omit for the Admiral host

    """

    return client.call(
        _get_kwargs(
            harbor_id=harbor_id,
        ),
        _parse_response,
    )


async def asyncio(
    *,
    client: ArmadaClient,
    harbor_id: str | Unset = UNSET,
) -> RuntimeLoginDiscoveryResult:
    """Discover runtime logins on a host

     List login locations on the Admiral host (or the Harbor named by harborId) that Armada does not
    track yet, ready to adopt. Read-only: nothing is created or moved. 503 when this Admiral has no
    host-side login operations.

    Args:
        harbor_id (str | Unset): Harbor to inspect; omit for the Admiral host

    """

    return await client.call_async(
        _get_kwargs(
            harbor_id=harbor_id,
        ),
        _parse_response,
    )
