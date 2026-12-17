from io import BytesIO
from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...types import File


def _get_kwargs(
    id: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/blackbox/{id}/download".format(
            id=quote(str(id), safe=""),
        ),
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> File:
    if response.status_code == 200:
        response_200 = File(payload=BytesIO(response.content))

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
) -> File:
    """Download a black box entry

     A .zip of every object of the entry plus manifest.json (BlackBoxDownloadManifest: entry, schema
    version, Armada version, objects, and any objects the store could not read).

    Args:
        id (str): Black box entry ID (bbx_ prefix)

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
) -> File:
    """Download a black box entry

     A .zip of every object of the entry plus manifest.json (BlackBoxDownloadManifest: entry, schema
    version, Armada version, objects, and any objects the store could not read).

    Args:
        id (str): Black box entry ID (bbx_ prefix)

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )
