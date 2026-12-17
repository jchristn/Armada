from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.branch_enumeration_result import BranchEnumerationResult
from ...models.enumeration_query import EnumerationQuery
from ...types import UNSET, Unset


def _get_kwargs(
    id: str,
    *,
    body: EnumerationQuery | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/vessels/{id}/branches/enumerate".format(
            id=quote(str(id), safe=""),
        ),
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> BranchEnumerationResult:
    if response.status_code == 200:
        response_200 = BranchEnumerationResult.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    body: EnumerationQuery | Unset = UNSET,
) -> BranchEnumerationResult:
    """Enumerate vessel branches

     One page of a vessel's branches (in git order, the default branch first), with its default branch
    and a git error when they could not be read. Paging and filters come from the JSON body
    (EnumerationQuery) or the querystring (maxResults 1 to 1000, default 10, skip, continuationToken).
    The ref list is read with one git command and cut to the page; ahead/behind is measured only for the
    branches on the page. A malformed body is 400.

    Args:
        id (str): Vessel ID (vsl_ prefix)
        body (EnumerationQuery | Unset):

    """

    return client.call(
        _get_kwargs(
            id=id,
            body=body,
        ),
        _parse_response,
    )


async def asyncio(
    id: str,
    *,
    client: ArmadaClient,
    body: EnumerationQuery | Unset = UNSET,
) -> BranchEnumerationResult:
    """Enumerate vessel branches

     One page of a vessel's branches (in git order, the default branch first), with its default branch
    and a git error when they could not be read. Paging and filters come from the JSON body
    (EnumerationQuery) or the querystring (maxResults 1 to 1000, default 10, skip, continuationToken).
    The ref list is read with one git command and cut to the page; ahead/behind is measured only for the
    branches on the page. A malformed body is 400.

    Args:
        id (str): Vessel ID (vsl_ prefix)
        body (EnumerationQuery | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
        ),
        _parse_response,
    )
