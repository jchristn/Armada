from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.publish_intent import PublishIntent
from ...models.publish_intent_abandon_request import PublishIntentAbandonRequest


def _get_kwargs(
    id: str,
    *,
    body: PublishIntentAbandonRequest,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/publish-intents/{id}/abandon".format(
            id=quote(str(id), safe=""),
        ),
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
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
    body: PublishIntentAbandonRequest,
) -> PublishIntent:
    """Give up a publish intent

     Frees a version that a stopped release claimed and never pushed. 409 after a push began: a version
    that may be at the registry is never free again.

    Args:
        id (str): Publish intent ID (pin_ prefix)
        body (PublishIntentAbandonRequest):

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
    body: PublishIntentAbandonRequest,
) -> PublishIntent:
    """Give up a publish intent

     Frees a version that a stopped release claimed and never pushed. 409 after a push began: a version
    that may be at the registry is never free again.

    Args:
        id (str): Publish intent ID (pin_ prefix)
        body (PublishIntentAbandonRequest):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
        ),
        _parse_response,
    )
