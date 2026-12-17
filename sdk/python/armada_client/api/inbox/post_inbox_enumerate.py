from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.enumeration_query import EnumerationQuery
from ...models.enumeration_result_of_inbox_item import EnumerationResultOfInboxItem
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    body: EnumerationQuery | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/inbox/enumerate",
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> EnumerationResultOfInboxItem:
    if response.status_code == 200:
        response_200 = EnumerationResultOfInboxItem.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: EnumerationQuery | Unset = UNSET,
) -> EnumerationResultOfInboxItem:
    """Enumerate the needs-you inbox

     One page of the items awaiting operator attention, paged at each source (missions, merge entries,
    and deployments are paged and counted in the database). Kinds are listed in a fixed urgency order
    (review, landing_failed, merge_failed, deployment_failed, deployment_approval, ask_proposal,
    cli_permission, failed, stalled_captain), newest first within a kind; TotalRecords is the exact
    count. Paging and filters come from the JSON body (EnumerationQuery) or the querystring (maxResults
    1 to 1000, default 10, skip, continuationToken).

    Args:
        body (EnumerationQuery | Unset):

    """

    return client.call(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )


async def asyncio(
    *,
    client: ArmadaClient,
    body: EnumerationQuery | Unset = UNSET,
) -> EnumerationResultOfInboxItem:
    """Enumerate the needs-you inbox

     One page of the items awaiting operator attention, paged at each source (missions, merge entries,
    and deployments are paged and counted in the database). Kinds are listed in a fixed urgency order
    (review, landing_failed, merge_failed, deployment_failed, deployment_approval, ask_proposal,
    cli_permission, failed, stalled_captain), newest first within a kind; TotalRecords is the exact
    count. Paging and filters come from the JSON body (EnumerationQuery) or the querystring (maxResults
    1 to 1000, default 10, skip, continuationToken).

    Args:
        body (EnumerationQuery | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )
