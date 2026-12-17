from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.harbor import Harbor


def _get_kwargs(
    id: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/harbors/{id}/disable".format(
            id=quote(str(id), safe=""),
        ),
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> Harbor:
    if response.status_code == 200:
        response_200 = Harbor.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
) -> Harbor:
    """[Experimental] Disable a Harbor

     Disables a Harbor so it keeps its docks but receives no new missions.

    Args:
        id (str): Harbor ID (hbr_ prefix)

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
) -> Harbor:
    """[Experimental] Disable a Harbor

     Disables a Harbor so it keeps its docks but receives no new missions.

    Args:
        id (str): Harbor ID (hbr_ prefix)

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )
