from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.mux_endpoint_show_result import MuxEndpointShowResult
from ...types import UNSET, Unset


def _get_kwargs(
    name: str,
    *,
    config_directory: str | Unset = UNSET,
    harbor_id: str | Unset = UNSET,
) -> dict[str, Any]:

    params: dict[str, Any] = {}

    params["configDirectory"] = config_directory

    params["harborId"] = harbor_id

    params = {k: v for k, v in params.items() if v is not UNSET and v is not None}

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/runtimes/mux/endpoints/{name}".format(
            name=quote(str(name), safe=""),
        ),
        "params": params,
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> MuxEndpointShowResult:
    if response.status_code == 200:
        response_200 = MuxEndpointShowResult.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    name: str,
    *,
    client: ArmadaClient,
    config_directory: str | Unset = UNSET,
    harbor_id: str | Unset = UNSET,
) -> MuxEndpointShowResult:
    """Inspect a saved Mux endpoint

     Returns one configured Mux endpoint, including tool capability and redacted header names.

    Args:
        name (str): Mux endpoint name
        config_directory (str | Unset): Optional Mux config directory override (a path on the
            machine that runs mux)
        harbor_id (str | Unset): Optional Harbor whose mux to ask; by default the caller's own
            connected Harbor

    """

    return client.call(
        _get_kwargs(
            name=name,
            config_directory=config_directory,
            harbor_id=harbor_id,
        ),
        _parse_response,
    )


async def asyncio(
    name: str,
    *,
    client: ArmadaClient,
    config_directory: str | Unset = UNSET,
    harbor_id: str | Unset = UNSET,
) -> MuxEndpointShowResult:
    """Inspect a saved Mux endpoint

     Returns one configured Mux endpoint, including tool capability and redacted header names.

    Args:
        name (str): Mux endpoint name
        config_directory (str | Unset): Optional Mux config directory override (a path on the
            machine that runs mux)
        harbor_id (str | Unset): Optional Harbor whose mux to ask; by default the caller's own
            connected Harbor

    """

    return await client.call_async(
        _get_kwargs(
            name=name,
            config_directory=config_directory,
            harbor_id=harbor_id,
        ),
        _parse_response,
    )
