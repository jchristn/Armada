from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.organization_tree_node import OrganizationTreeNode
from ...types import UNSET, Unset


def _get_kwargs(
    id: str,
    *,
    include_retired: str | Unset = UNSET,
) -> dict[str, Any]:

    params: dict[str, Any] = {}

    params["includeRetired"] = include_retired

    params = {k: v for k, v in params.items() if v is not UNSET and v is not None}

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/organization/tree/{id}".format(
            id=quote(str(id), safe=""),
        ),
        "params": params,
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> OrganizationTreeNode:
    if response.status_code == 200:
        response_200 = OrganizationTreeNode.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    include_retired: str | Unset = UNSET,
) -> OrganizationTreeNode:
    """Get the tree below an employee

     Returns the employee with everyone below it that the caller may see.

    Args:
        id (str): Employee ID (emp_ prefix)
        include_retired (str | Unset): Whether retired employees are shown (default false)

    """

    return client.call(
        _get_kwargs(
            id=id,
            include_retired=include_retired,
        ),
        _parse_response,
    )


async def asyncio(
    id: str,
    *,
    client: ArmadaClient,
    include_retired: str | Unset = UNSET,
) -> OrganizationTreeNode:
    """Get the tree below an employee

     Returns the employee with everyone below it that the caller may see.

    Args:
        id (str): Employee ID (emp_ prefix)
        include_retired (str | Unset): Whether retired employees are shown (default false)

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            include_retired=include_retired,
        ),
        _parse_response,
    )
