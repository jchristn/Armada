from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.captain import Captain
from ...models.captain_not_quarantined import CaptainNotQuarantined


def _get_kwargs(
    id: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/captains/{id}/unquarantine".format(
            id=quote(str(id), safe=""),
        ),
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> Captain | CaptainNotQuarantined:
    if response.status_code == 200:

        def _parse_response_200(data: object) -> Captain | CaptainNotQuarantined:
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                response_200_type_0 = Captain.from_dict(data)

                return response_200_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            if not isinstance(data, dict):
                raise TypeError()
            response_200_type_1 = CaptainNotQuarantined.from_dict(data)

            return response_200_type_1

        response_200 = _parse_response_200(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
) -> Captain | CaptainNotQuarantined:
    """Lift a captain's quarantine

    Args:
        id (str): Captain ID (cpt_ prefix)

    """

    return client.call(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )


async def asyncio(
    id: str,
    *,
    client: ArmadaClient,
) -> Captain | CaptainNotQuarantined:
    """Lift a captain's quarantine

    Args:
        id (str): Captain ID (cpt_ prefix)

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )
