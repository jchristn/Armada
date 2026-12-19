from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.tool_server_probe_result import ToolServerProbeResult


def _get_kwargs(
    id: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/tool-servers/{id}/probe".format(
            id=quote(str(id), safe=""),
        ),
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> ToolServerProbeResult:
    if response.status_code == 200:
        response_200 = ToolServerProbeResult.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
) -> ToolServerProbeResult:
    """Probe a tool server

     Tenant admins. Asks the server for its tools over MCP (initialize, then tools/list) and records
    Healthy, Unhealthy or NotProbed (a stdio server that runs only on Harbors) with the tools found. An
    Http server is reached through the outbound address policy.

    Args:
        id (str): Tool server ID (tls_ prefix) or name

    """

    return client.call(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )


async def asyncio(
    id: str,
    *,
    client: ArmadaClient,
) -> ToolServerProbeResult:
    """Probe a tool server

     Tenant admins. Asks the server for its tools over MCP (initialize, then tools/list) and records
    Healthy, Unhealthy or NotProbed (a stdio server that runs only on Harbors) with the tools found. An
    Http server is reached through the outbound address policy.

    Args:
        id (str): Tool server ID (tls_ prefix) or name

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )
