from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.enumeration_query import EnumerationQuery
from ...models.mux_endpoint_page import MuxEndpointPage
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    body: EnumerationQuery | Unset = UNSET,
    config_directory: str | Unset = UNSET,
    harbor_id: str | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    params: dict[str, Any] = {}

    params["configDirectory"] = config_directory

    params["harborId"] = harbor_id

    params["maxResults"] = max_results

    params["skip"] = skip

    params["continuationToken"] = continuation_token

    params = {k: v for k, v in params.items() if v is not UNSET and v is not None}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/runtimes/mux/endpoints/enumerate",
        "params": params,
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> MuxEndpointPage:
    if response.status_code == 200:
        response_200 = MuxEndpointPage.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: EnumerationQuery | Unset = UNSET,
    config_directory: str | Unset = UNSET,
    harbor_id: str | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
) -> MuxEndpointPage:
    """Enumerate saved Mux endpoints (body query)

     The POST twin of GET /api/v1/runtimes/mux/endpoints: paging comes from the JSON body
    (EnumerationQuery: MaxResults 1 to 1000, default 10, Skip, ContinuationToken) with querystring
    values applied on top; configDirectory and harborId are querystring parameters.

    Args:
        config_directory (str | Unset): Optional Mux config directory override (a path on the
            machine that runs mux)
        harbor_id (str | Unset): Optional Harbor whose mux to ask; by default the caller's own
            connected Harbor
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        body (EnumerationQuery | Unset):

    """

    return client.call(
        _get_kwargs(
            body=body,
            config_directory=config_directory,
            harbor_id=harbor_id,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
        ),
        _parse_response,
    )


async def asyncio(
    *,
    client: ArmadaClient,
    body: EnumerationQuery | Unset = UNSET,
    config_directory: str | Unset = UNSET,
    harbor_id: str | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
) -> MuxEndpointPage:
    """Enumerate saved Mux endpoints (body query)

     The POST twin of GET /api/v1/runtimes/mux/endpoints: paging comes from the JSON body
    (EnumerationQuery: MaxResults 1 to 1000, default 10, Skip, ContinuationToken) with querystring
    values applied on top; configDirectory and harborId are querystring parameters.

    Args:
        config_directory (str | Unset): Optional Mux config directory override (a path on the
            machine that runs mux)
        harbor_id (str | Unset): Optional Harbor whose mux to ask; by default the caller's own
            connected Harbor
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        body (EnumerationQuery | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
            config_directory=config_directory,
            harbor_id=harbor_id,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
        ),
        _parse_response,
    )
