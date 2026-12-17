from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.mux_endpoint_page import MuxEndpointPage
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    config_directory: str | Unset = UNSET,
    harbor_id: str | Unset = UNSET,
) -> dict[str, Any]:

    params: dict[str, Any] = {}

    params["maxResults"] = max_results

    params["skip"] = skip

    params["continuationToken"] = continuation_token

    params["configDirectory"] = config_directory

    params["harborId"] = harbor_id

    params = {k: v for k, v in params.items() if v is not UNSET and v is not None}

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/runtimes/mux/endpoints",
        "params": params,
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> MuxEndpointPage:
    if response.status_code == 200:
        response_200 = MuxEndpointPage.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    config_directory: str | Unset = UNSET,
    harbor_id: str | Unset = UNSET,
) -> MuxEndpointPage:
    """Enumerate saved Mux endpoints

     One page of the endpoints configured in the selected Mux config directory, ordered by name, with
    secret values redacted. mux reads its whole configuration file, so the Admiral pages its answer:
    Objects is one page and TotalRecords counts every saved endpoint. Mux runs on the caller's connected
    Harbor (or another Harbor the tenant may use); only a standalone Admiral with no eligible Harbor
    runs it locally.

    Args:
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        config_directory (str | Unset): Optional Mux config directory override (a path on the
            machine that runs mux)
        harbor_id (str | Unset): Optional Harbor whose mux to ask; by default the caller's own
            connected Harbor

    """

    return client.call(
        _get_kwargs(
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            config_directory=config_directory,
            harbor_id=harbor_id,
        ),
        _parse_response,
    )


async def asyncio(
    *,
    client: ArmadaClient,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    config_directory: str | Unset = UNSET,
    harbor_id: str | Unset = UNSET,
) -> MuxEndpointPage:
    """Enumerate saved Mux endpoints

     One page of the endpoints configured in the selected Mux config directory, ordered by name, with
    secret values redacted. mux reads its whole configuration file, so the Admiral pages its answer:
    Objects is one page and TotalRecords counts every saved endpoint. Mux runs on the caller's connected
    Harbor (or another Harbor the tenant may use); only a standalone Admiral with no eligible Harbor
    runs it locally.

    Args:
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        config_directory (str | Unset): Optional Mux config directory override (a path on the
            machine that runs mux)
        harbor_id (str | Unset): Optional Harbor whose mux to ask; by default the caller's own
            connected Harbor

    """

    return await client.call_async(
        _get_kwargs(
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            config_directory=config_directory,
            harbor_id=harbor_id,
        ),
        _parse_response,
    )
