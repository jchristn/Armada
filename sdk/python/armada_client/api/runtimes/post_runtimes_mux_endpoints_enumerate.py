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
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    params: dict[str, Any] = {}

    params["configDirectory"] = config_directory

    params["harborId"] = harbor_id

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
        body (EnumerationQuery | Unset):

    """

    return client.call(
        _get_kwargs(
            body=body,
            config_directory=config_directory,
            harbor_id=harbor_id,
        ),
        _parse_response,
    )


async def asyncio(
    *,
    client: ArmadaClient,
    body: EnumerationQuery | Unset = UNSET,
    config_directory: str | Unset = UNSET,
    harbor_id: str | Unset = UNSET,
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
        body (EnumerationQuery | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
            config_directory=config_directory,
            harbor_id=harbor_id,
        ),
        _parse_response,
    )
