from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...types import UNSET, Unset


def _get_kwargs(
    id: str,
    *,
    redact_hosts: bool | Unset = UNSET,
) -> dict[str, Any]:

    params: dict[str, Any] = {}

    params["redactHosts"] = redact_hosts

    params = {k: v for k, v in params.items() if v is not UNSET and v is not None}

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/missions/{id}/blackbox/brief".format(
            id=quote(str(id), safe=""),
        ),
        "params": params,
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> str:
    if response.status_code == 200:
        response_200 = response.text
        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    redact_hosts: bool | Unset = UNSET,
) -> str:
    """Get the FIX THIS brief of a mission's current black box entry

     The FIX THIS brief as text/markdown, rendered live from the record (with the ten newest notes), with
    an ETag (its SHA-256). There is one brief per entry, written for a coding agent asked to FIX THIS.
    400 InvalidArgument (field redactHosts) when redactHosts is not a boolean; 404 BlackBoxNotFound when
    there is no visible entry.

    Args:
        id (str): Mission ID (msn_ prefix)
        redact_hosts (bool | Unset): Strip absolute paths, host names and user names (for sharing
            outside the installation)

    """

    return client.call(
        _get_kwargs(
            id=id,
            redact_hosts=redact_hosts,
        ),
        _parse_response,
    )


async def asyncio(
    id: str,
    *,
    client: ArmadaClient,
    redact_hosts: bool | Unset = UNSET,
) -> str:
    """Get the FIX THIS brief of a mission's current black box entry

     The FIX THIS brief as text/markdown, rendered live from the record (with the ten newest notes), with
    an ETag (its SHA-256). There is one brief per entry, written for a coding agent asked to FIX THIS.
    400 InvalidArgument (field redactHosts) when redactHosts is not a boolean; 404 BlackBoxNotFound when
    there is no visible entry.

    Args:
        id (str): Mission ID (msn_ prefix)
        redact_hosts (bool | Unset): Strip absolute paths, host names and user names (for sharing
            outside the installation)

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            redact_hosts=redact_hosts,
        ),
        _parse_response,
    )
