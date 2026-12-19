from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.enumeration_result_of_organization_tree_node import EnumerationResultOfOrganizationTreeNode
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    include_retired: str | Unset = UNSET,
) -> dict[str, Any]:

    params: dict[str, Any] = {}

    params["maxResults"] = max_results

    params["skip"] = skip

    params["continuationToken"] = continuation_token

    params["includeRetired"] = include_retired

    params = {k: v for k, v in params.items() if v is not UNSET and v is not None}

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/organization/tree",
        "params": params,
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> EnumerationResultOfOrganizationTreeNode:
    if response.status_code == 200:
        response_200 = EnumerationResultOfOrganizationTreeNode.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    include_retired: str | Unset = UNSET,
) -> EnumerationResultOfOrganizationTreeNode:
    """Get the organization tree

     One page of the trees the caller may see, by the name of the root, each with everyone below it. A
    page counts trees. An employee whose manager the caller may not see stands at the top of a tree of
    its own. Health combines the latest report of an employee, when it is at most seven days old, with
    what Armada measured, and HealthReasons says why.

    Args:
        max_results (int | Unset): Most records to return, 1 to 1000 (default 100)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        include_retired (str | Unset): Whether retired employees are shown (default false)

    """

    return client.call(
        _get_kwargs(
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            include_retired=include_retired,
        ),
        _parse_response,
    )


async def asyncio(
    *,
    client: ArmadaClient,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    include_retired: str | Unset = UNSET,
) -> EnumerationResultOfOrganizationTreeNode:
    """Get the organization tree

     One page of the trees the caller may see, by the name of the root, each with everyone below it. A
    page counts trees. An employee whose manager the caller may not see stands at the top of a tree of
    its own. Health combines the latest report of an employee, when it is at most seven days old, with
    what Armada measured, and HealthReasons says why.

    Args:
        max_results (int | Unset): Most records to return, 1 to 1000 (default 100)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        include_retired (str | Unset): Whether retired employees are shown (default false)

    """

    return await client.call_async(
        _get_kwargs(
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            include_retired=include_retired,
        ),
        _parse_response,
    )
