from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.harbor_probe_request import HarborProbeRequest
from ...models.host_command_result import HostCommandResult
from ...types import UNSET, Unset


def _get_kwargs(
    id: str,
    *,
    body: HarborProbeRequest | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/harbors/{id}/probe".format(
            id=quote(str(id), safe=""),
        ),
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> HostCommandResult:
    if response.status_code == 200:
        response_200 = HostCommandResult.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    body: HarborProbeRequest | Unset = UNSET,
) -> HostCommandResult:
    """[Experimental] Probe a Harbor

     Runs a one-off host command (default: git --version) on a connected Harbor over its link and returns
    the result. Verifies the end-to-end server-issues-work / Harbor-replies loop.

    Args:
        id (str): Harbor ID (hbr_ prefix)
        body (HarborProbeRequest | Unset):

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
    body: HarborProbeRequest | Unset = UNSET,
) -> HostCommandResult:
    """[Experimental] Probe a Harbor

     Runs a one-off host command (default: git --version) on a connected Harbor over its link and returns
    the result. Verifies the end-to-end server-issues-work / Harbor-replies loop.

    Args:
        id (str): Harbor ID (hbr_ prefix)
        body (HarborProbeRequest | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
        ),
        _parse_response,
    )
