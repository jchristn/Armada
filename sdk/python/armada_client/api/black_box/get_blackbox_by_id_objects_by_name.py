from io import BytesIO
from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...types import UNSET, File, Unset


def _get_kwargs(
    id: str,
    name: str,
    *,
    offset: int | Unset = UNSET,
    length: int | Unset = UNSET,
) -> dict[str, Any]:

    params: dict[str, Any] = {}

    params["offset"] = offset

    params["length"] = length

    params = {k: v for k, v in params.items() if v is not UNSET and v is not None}

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/blackbox/{id}/objects/{name}".format(
            id=quote(str(id), safe=""),
            name=quote(str(name), safe=""),
        ),
        "params": params,
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> File:
    if response.status_code == 200:
        response_200 = File(payload=BytesIO(response.content))

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    name: str,
    *,
    client: ArmadaClient,
    offset: int | Unset = UNSET,
    length: int | Unset = UNSET,
) -> File:
    """Read a black box object

     The object's bytes with its own Content-Type and ETag (the SHA-256 of the bytes returned, so a range
    has its own ETag; X-BlackBox-Stored-Sha256 is the stored object's SHA-256, verified on read). Encode
    a name with a folder as one path segment (evidence%2Fgit-status.txt). offset and length page through
    a large object: at most 1 MB per read (default 1 MB); X-BlackBox-Total-Bytes, X-BlackBox-Offset and,
    when more remains, X-BlackBox-Next-Offset say where the next read starts. 400 InvalidArgument for a
    negative offset or a length outside 1 to 1048576; 404 BlackBoxNotFound for an unknown entry or
    object; 409 BlackBoxObjectCorrupt when the SHA-256 does not match; 410 BlackBoxObjectMissing when
    the store lost it; 503 BlackBoxStoreUnavailable.

    Args:
        id (str): Black box entry ID (bbx_ prefix)
        name (str): Object name, URL-encoded (for example record.json or evidence%2Fdiff.patch)
        offset (int | Unset): Byte offset (default 0)
        length (int | Unset): Bytes to read (1-1048576, default 1048576)

    """

    return client.call(
        _get_kwargs(
            id=id,
            name=name,
            offset=offset,
            length=length,
        ),
        _parse_response,
    )


async def asyncio(
    id: str,
    name: str,
    *,
    client: ArmadaClient,
    offset: int | Unset = UNSET,
    length: int | Unset = UNSET,
) -> File:
    """Read a black box object

     The object's bytes with its own Content-Type and ETag (the SHA-256 of the bytes returned, so a range
    has its own ETag; X-BlackBox-Stored-Sha256 is the stored object's SHA-256, verified on read). Encode
    a name with a folder as one path segment (evidence%2Fgit-status.txt). offset and length page through
    a large object: at most 1 MB per read (default 1 MB); X-BlackBox-Total-Bytes, X-BlackBox-Offset and,
    when more remains, X-BlackBox-Next-Offset say where the next read starts. 400 InvalidArgument for a
    negative offset or a length outside 1 to 1048576; 404 BlackBoxNotFound for an unknown entry or
    object; 409 BlackBoxObjectCorrupt when the SHA-256 does not match; 410 BlackBoxObjectMissing when
    the store lost it; 503 BlackBoxStoreUnavailable.

    Args:
        id (str): Black box entry ID (bbx_ prefix)
        name (str): Object name, URL-encoded (for example record.json or evidence%2Fdiff.patch)
        offset (int | Unset): Byte offset (default 0)
        length (int | Unset): Bytes to read (1-1048576, default 1048576)

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            name=name,
            offset=offset,
            length=length,
        ),
        _parse_response,
    )
