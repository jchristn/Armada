from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.reveal_request import RevealRequest
from ...models.revealed_secret import RevealedSecret
from ...types import UNSET, Unset


def _get_kwargs(
    id: str,
    *,
    body: RevealRequest | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/secrets/{id}/reveal".format(
            id=quote(str(id), safe=""),
        ),
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> RevealedSecret:
    if response.status_code == 200:
        response_200 = RevealedSecret.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    body: RevealRequest | Unset = UNSET,
) -> RevealedSecret:
    """Reveal a secret

     Returns the value of a secret the Admiral stores. A tenant admin's elevated session gives a reason
    (at most 1,000 characters). A personal token reveals only the secrets its reveal scope names and
    gives no reason (OutsideRevealScope; RevealScopeSuspended when the admin who scoped it lost the
    role). Every other credential is refused (PersonOnly), and so is the remote-access Proxy. A value
    the Admiral cannot read answers NotRevealable and says where it lives. The reveal is recorded with
    the token and the admin who scoped it, and secret.revealed tells the tenant's admins. The answer is
    never cached or logged.

    Args:
        id (str): Secret ID (sec_ prefix) or name
        body (RevealRequest | Unset):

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
    body: RevealRequest | Unset = UNSET,
) -> RevealedSecret:
    """Reveal a secret

     Returns the value of a secret the Admiral stores. A tenant admin's elevated session gives a reason
    (at most 1,000 characters). A personal token reveals only the secrets its reveal scope names and
    gives no reason (OutsideRevealScope; RevealScopeSuspended when the admin who scoped it lost the
    role). Every other credential is refused (PersonOnly), and so is the remote-access Proxy. A value
    the Admiral cannot read answers NotRevealable and says where it lives. The reveal is recorded with
    the token and the admin who scoped it, and secret.revealed tells the tenant's admins. The answer is
    never cached or logged.

    Args:
        id (str): Secret ID (sec_ prefix) or name
        body (RevealRequest | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
        ),
        _parse_response,
    )
