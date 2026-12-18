from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.secret import Secret
from ...models.secret_write_request import SecretWriteRequest


def _get_kwargs(
    id: str,
    *,
    body: SecretWriteRequest,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "put",
        "url": "/api/v1/secrets/{id}".format(
            id=quote(str(id), safe=""),
        ),
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> Secret:
    if response.status_code == 200:
        response_200 = Secret.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    body: SecretWriteRequest,
) -> Secret:
    """Change a secret

     Renames a secret, describes it, or replaces its value; a field left out is kept. Tenant admins, from
    an elevated session. The old value is not kept. Refused through the remote-access Proxy.

    Args:
        id (str): Secret ID (sec_ prefix) or name
        body (SecretWriteRequest):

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
    body: SecretWriteRequest,
) -> Secret:
    """Change a secret

     Renames a secret, describes it, or replaces its value; a field left out is kept. Tenant admins, from
    an elevated session. The old value is not kept. Refused through the remote-access Proxy.

    Args:
        id (str): Secret ID (sec_ prefix) or name
        body (SecretWriteRequest):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
        ),
        _parse_response,
    )
