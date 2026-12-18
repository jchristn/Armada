from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.reveal_scope import RevealScope
from ...models.reveal_scope_request import RevealScopeRequest


def _get_kwargs(
    id: str,
    *,
    body: RevealScopeRequest,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "put",
        "url": "/api/v1/credentials/{id}/reveal-scope".format(
            id=quote(str(id), safe=""),
        ),
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> RevealScope:
    if response.status_code == 200:
        response_200 = RevealScope.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    body: RevealScopeRequest,
) -> RevealScope:
    """Set the reveal scope of a token

     Names the secrets a personal token may reveal, by id or name; an empty list takes the right away. A
    tenant admin's act from an elevated session: no token sets a scope, its own or another's. Setting it
    again confirms a suspended scope. Refused through the remote-access Proxy.

    Args:
        id (str): Credential ID (crd_ prefix)
        body (RevealScopeRequest):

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
    body: RevealScopeRequest,
) -> RevealScope:
    """Set the reveal scope of a token

     Names the secrets a personal token may reveal, by id or name; an empty list takes the right away. A
    tenant admin's act from an elevated session: no token sets a scope, its own or another's. Setting it
    again confirms a suspended scope. Refused through the remote-access Proxy.

    Args:
        id (str): Credential ID (crd_ prefix)
        body (RevealScopeRequest):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
        ),
        _parse_response,
    )
