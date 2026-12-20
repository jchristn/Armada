from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.tool_server import ToolServer
from ...models.tool_server_request import ToolServerRequest


def _get_kwargs(
    id: str,
    *,
    body: ToolServerRequest,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "put",
        "url": "/api/v1/tool-servers/{id}".format(
            id=quote(str(id), safe=""),
        ),
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> ToolServer:
    if response.status_code == 200:
        response_200 = ToolServer.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    body: ToolServerRequest,
) -> ToolServer:
    """Change a tool server

     Tenant admins. A field left out is kept. A change of its command, address or transport sets its
    health back to Unknown until the next probe. The Command, Arguments and Hosts of a stdio server are
    a stored command. Naming a secret, or changing the address or a command of a record that has one,
    takes a signed-in person with an elevation: a token is refused (403 PersonOnly, ElevationRequired or
    AccountHeld). Creating or changing a stored command takes a signed-in person with an elevation, at
    the Admiral and not through the remote-access Proxy: a token is refused (403 PersonOnly,
    ElevationRequired or AccountHeld). Where the command can run on the Admiral's own host, while it
    holds more than one tenant, server admins only (403 AdmiralHostAdminOnly). A change that sets no new
    command, and running a stored command later, are not held.

    Args:
        id (str): Tool server ID (tls_ prefix) or name
        body (ToolServerRequest):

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
    body: ToolServerRequest,
) -> ToolServer:
    """Change a tool server

     Tenant admins. A field left out is kept. A change of its command, address or transport sets its
    health back to Unknown until the next probe. The Command, Arguments and Hosts of a stdio server are
    a stored command. Naming a secret, or changing the address or a command of a record that has one,
    takes a signed-in person with an elevation: a token is refused (403 PersonOnly, ElevationRequired or
    AccountHeld). Creating or changing a stored command takes a signed-in person with an elevation, at
    the Admiral and not through the remote-access Proxy: a token is refused (403 PersonOnly,
    ElevationRequired or AccountHeld). Where the command can run on the Admiral's own host, while it
    holds more than one tenant, server admins only (403 AdmiralHostAdminOnly). A change that sets no new
    command, and running a stored command later, are not held.

    Args:
        id (str): Tool server ID (tls_ prefix) or name
        body (ToolServerRequest):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
        ),
        _parse_response,
    )
