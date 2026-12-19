from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.chat_app_manifest import ChatAppManifest
from ...types import UNSET, Unset


def _get_kwargs(
    provider: str,
    *,
    name: str | Unset = UNSET,
    connection_id: str | Unset = UNSET,
    app_id: str | Unset = UNSET,
    address: str | Unset = UNSET,
) -> dict[str, Any]:

    params: dict[str, Any] = {}

    params["name"] = name

    params["connectionId"] = connection_id

    params["appId"] = app_id

    params["address"] = address

    params = {k: v for k, v in params.items() if v is not UNSET and v is not None}

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/chat/manifests/{provider}".format(
            provider=quote(str(provider), safe=""),
        ),
        "params": params,
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> ChatAppManifest:
    if response.status_code == 200:
        response_200 = ChatAppManifest.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    provider: str,
    *,
    client: ArmadaClient,
    name: str | Unset = UNSET,
    connection_id: str | Unset = UNSET,
    app_id: str | Unset = UNSET,
    address: str | Unset = UNSET,
) -> ChatAppManifest:
    """Get the app manifest for Slack or Teams

     What creates Armada's app at the service: Content to copy, and CreateUrl, where it goes (for Slack
    it opens with the manifest filled in). For Teams also Package, the zip to upload in base64, and
    MessagingEndpoint, the address to enter for the bot. Holds no secret.

    Args:
        provider (str): Slack or Teams
        name (str | Unset): Name of the app, at most 30 characters (default Armada)
        connection_id (str | Unset): Teams: the connection (id or name), which gives the app id
            and the messaging endpoint
        app_id (str | Unset): Teams, without a connection: the application (client) id
        address (str | Unset): Teams: the public https address of this Admiral (default
            a2a.publicBaseUrl)

    """

    return client.call(
        _get_kwargs(
            provider=provider,
            name=name,
            connection_id=connection_id,
            app_id=app_id,
            address=address,
        ),
        _parse_response,
    )


async def asyncio(
    provider: str,
    *,
    client: ArmadaClient,
    name: str | Unset = UNSET,
    connection_id: str | Unset = UNSET,
    app_id: str | Unset = UNSET,
    address: str | Unset = UNSET,
) -> ChatAppManifest:
    """Get the app manifest for Slack or Teams

     What creates Armada's app at the service: Content to copy, and CreateUrl, where it goes (for Slack
    it opens with the manifest filled in). For Teams also Package, the zip to upload in base64, and
    MessagingEndpoint, the address to enter for the bot. Holds no secret.

    Args:
        provider (str): Slack or Teams
        name (str | Unset): Name of the app, at most 30 characters (default Armada)
        connection_id (str | Unset): Teams: the connection (id or name), which gives the app id
            and the messaging endpoint
        app_id (str | Unset): Teams, without a connection: the application (client) id
        address (str | Unset): Teams: the public https address of this Admiral (default
            a2a.publicBaseUrl)

    """

    return await client.call_async(
        _get_kwargs(
            provider=provider,
            name=name,
            connection_id=connection_id,
            app_id=app_id,
            address=address,
        ),
        _parse_response,
    )
