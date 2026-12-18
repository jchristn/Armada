from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.credential import Credential
from ...models.credential_input import CredentialInput


def _get_kwargs(
    id: str,
    *,
    body: CredentialInput,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "put",
        "url": "/api/v1/credentials/{id}".format(
            id=quote(str(id), safe=""),
        ),
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> Credential:
    if response.status_code == 200:
        response_200 = Credential.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    body: CredentialInput,
) -> Credential:
    """Update credential

     Changes the name, the expiry and whether the credential works. Enabling it again or letting it last
    longer needs an elevated session.

    Args:
        id (str): Credential ID (crd_ prefix)
        body (CredentialInput):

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
    body: CredentialInput,
) -> Credential:
    """Update credential

     Changes the name, the expiry and whether the credential works. Enabling it again or letting it last
    longer needs an elevated session.

    Args:
        id (str): Credential ID (crd_ prefix)
        body (CredentialInput):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
        ),
        _parse_response,
    )
