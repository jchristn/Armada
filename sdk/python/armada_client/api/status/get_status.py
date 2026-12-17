from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.armada_status import ArmadaStatus


def _get_kwargs() -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/status",
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> ArmadaStatus:
    if response.status_code == 200:
        response_200 = ArmadaStatus.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
) -> ArmadaStatus:
    """Get Armada status

     Returns aggregate status including captain counts, mission breakdown, active voyages, and recent
    signals. A global administrator sees every tenant; any other caller sees only its own tenant.

    """

    return client.call(_get_kwargs(), _parse_response)


async def asyncio(
    *,
    client: ArmadaClient,
) -> ArmadaStatus:
    """Get Armada status

     Returns aggregate status including captain counts, mission breakdown, active voyages, and recent
    signals. A global administrator sees every tenant; any other caller sees only its own tenant.

    """

    return await client.call_async(_get_kwargs(), _parse_response)
