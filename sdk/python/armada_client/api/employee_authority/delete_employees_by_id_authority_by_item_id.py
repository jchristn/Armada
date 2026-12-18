from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.authority_item import AuthorityItem


def _get_kwargs(
    id: str,
    item_id: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "delete",
        "url": "/api/v1/employees/{id}/authority/{item_id}".format(
            id=quote(str(id), safe=""),
            item_id=quote(str(item_id), safe=""),
        ),
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> AuthorityItem:
    if response.status_code == 200:
        response_200 = AuthorityItem.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    item_id: str,
    *,
    client: ArmadaClient,
) -> AuthorityItem:
    """Revoke an authority

     Takes the item away at once, and stops what was passed down from it. The item stays in the list as a
    record.

    Args:
        id (str): Employee ID (emp_ prefix)
        item_id (str): Authority item ID (aui_ prefix)

    """

    return client.call(
        _get_kwargs(
            id=id,
            item_id=item_id,
        ),
        _parse_response,
    )


async def asyncio(
    id: str,
    item_id: str,
    *,
    client: ArmadaClient,
) -> AuthorityItem:
    """Revoke an authority

     Takes the item away at once, and stops what was passed down from it. The item stays in the list as a
    record.

    Args:
        id (str): Employee ID (emp_ prefix)
        item_id (str): Authority item ID (aui_ prefix)

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            item_id=item_id,
        ),
        _parse_response,
    )
