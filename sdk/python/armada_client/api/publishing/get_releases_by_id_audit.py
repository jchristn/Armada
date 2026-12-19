from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.release_audit import ReleaseAudit


def _get_kwargs(
    id: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/releases/{id}/audit".format(
            id=quote(str(id), safe=""),
        ),
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> ReleaseAudit:
    if response.status_code == 200:
        response_200 = ReleaseAudit.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
) -> ReleaseAudit:
    """Get a release's audit record

     Who approved the version, who built, verified and published it, under which grant, on which host,
    with which hashes, to which addresses, and every outward post made for it. Missing names what is not
    known. It holds names and hashes and never a secret value.

    Args:
        id (str): Release ID (rel_ prefix)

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
) -> ReleaseAudit:
    """Get a release's audit record

     Who approved the version, who built, verified and published it, under which grant, on which host,
    with which hashes, to which addresses, and every outward post made for it. Missing names what is not
    known. It holds names and hashes and never a secret value.

    Args:
        id (str): Release ID (rel_ prefix)

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )
