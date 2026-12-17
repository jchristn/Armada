from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.server_rebuild_none import ServerRebuildNone
from ...models.server_rebuild_status import ServerRebuildStatus


def _get_kwargs() -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/server/rebuild/status",
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> ServerRebuildNone | ServerRebuildStatus:
    if response.status_code == 200:

        def _parse_response_200(data: object) -> ServerRebuildNone | ServerRebuildStatus:
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                response_200_type_0 = ServerRebuildStatus.from_dict(data)

                return response_200_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            if not isinstance(data, dict):
                raise TypeError()
            response_200_type_1 = ServerRebuildNone.from_dict(data)

            return response_200_type_1

        response_200 = _parse_response_200(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
) -> ServerRebuildNone | ServerRebuildStatus:
    """[Experimental] Get the latest rebuild status

     Returns the most recent Admiral rebuild status and its accumulated build log, or {"Status":null}
    when no rebuild has run (earlier servers returned the string "none").

    """

    return client.call(_get_kwargs(), _parse_response)


async def asyncio(
    *,
    client: ArmadaClient,
) -> ServerRebuildNone | ServerRebuildStatus:
    """[Experimental] Get the latest rebuild status

     Returns the most recent Admiral rebuild status and its accumulated build log, or {"Status":null}
    when no rebuild has run (earlier servers returned the string "none").

    """

    return await client.call_async(_get_kwargs(), _parse_response)
