from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.a2a_signing_key import A2ASigningKey


def _get_kwargs() -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/a2a/signing-keys",
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> list[A2ASigningKey]:
    if response.status_code == 200:
        response_200 = []
        _response_200 = response.json()
        for response_200_item_data in _response_200:
            response_200_item = A2ASigningKey.from_dict(response_200_item_data)

            response_200.append(response_200_item)

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
) -> list[A2ASigningKey]:
    """List the card signing keys

     The keys that sign the tenant's Agent Cards and still verify one: the active key, and the previous
    key until its period (a2a.previousKeyDays) ends. Only public halves are returned. The same public
    keys are served without a credential at /a2a/{tenant}/.well-known/jwks.json.

    """

    return client.call(_get_kwargs(), _parse_response)


async def asyncio(
    *,
    client: ArmadaClient,
) -> list[A2ASigningKey]:
    """List the card signing keys

     The keys that sign the tenant's Agent Cards and still verify one: the active key, and the previous
    key until its period (a2a.previousKeyDays) ends. Only public halves are returned. The same public
    keys are served without a credential at /a2a/{tenant}/.well-known/jwks.json.

    """

    return await client.call_async(_get_kwargs(), _parse_response)
