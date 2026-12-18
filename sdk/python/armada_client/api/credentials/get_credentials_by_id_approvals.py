from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.lent_approvals import LentApprovals


def _get_kwargs(
    id: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/credentials/{id}/approvals".format(
            id=quote(str(id), safe=""),
        ),
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> LentApprovals:
    if response.status_code == 200:
        response_200 = LentApprovals.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
) -> LentApprovals:
    """Get the approvals lent to a token

     Lists the kinds of approval the token may give for its owner over MCP, with the vessel, the expiry
    and the last use of each. A token starts with none.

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
) -> LentApprovals:
    """Get the approvals lent to a token

     Lists the kinds of approval the token may give for its owner over MCP, with the vessel, the expiry
    and the last use of each. A token starts with none.

    Args:
        id (str): Credential ID (crd_ prefix)

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )
