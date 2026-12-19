from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.publish_intent import PublishIntent


def _get_kwargs(
    id: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/publish-intents/{id}".format(
            id=quote(str(id), safe=""),
        ),
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> PublishIntent:
    if response.status_code == 200:
        response_200 = PublishIntent.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
) -> PublishIntent:
    """Get a publish intent

     The claim of one release on one version, its state, the digest that was built, the digest the
    registry serves, and the parts of an image or a set of files.

    Args:
        id (str): Publish intent ID (pin_ prefix)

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
) -> PublishIntent:
    """Get a publish intent

     The claim of one release on one version, its state, the digest that was built, the digest the
    registry serves, and the parts of an image or a set of files.

    Args:
        id (str): Publish intent ID (pin_ prefix)

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )
