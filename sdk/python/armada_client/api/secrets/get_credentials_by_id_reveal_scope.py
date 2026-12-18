from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.reveal_scope import RevealScope


def _get_kwargs(
    id: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/credentials/{id}/reveal-scope".format(
            id=quote(str(id), safe=""),
        ),
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> RevealScope:
    if response.status_code == 200:
        response_200 = RevealScope.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
) -> RevealScope:
    """Get the reveal scope of a token

     The secrets a personal token may reveal, who set each and when it last revealed it. Suspended is
    true while the admin who set it is no longer an admin of the tenant. For the token's owner and the
    tenant's admins.

    Args:
        id (str): Credential ID (crd_ prefix)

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
) -> RevealScope:
    """Get the reveal scope of a token

     The secrets a personal token may reveal, who set each and when it last revealed it. Suspended is
    true while the admin who set it is no longer an admin of the tenant. For the token's owner and the
    tenant's admins.

    Args:
        id (str): Credential ID (crd_ prefix)

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )
