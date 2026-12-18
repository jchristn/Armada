from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.credential import Credential
from ...models.credential_issue_request import CredentialIssueRequest
from ...models.idempotent_replay_notice import IdempotentReplayNotice
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    body: CredentialIssueRequest,
    idempotency_key: str | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}
    if not isinstance(idempotency_key, Unset):
        headers["Idempotency-Key"] = idempotency_key

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/credentials",
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> Credential | IdempotentReplayNotice:
    if response.status_code == 201:
        response_201 = Credential.from_dict(response.json())

        return response_201

    if response.status_code == 208:
        response_208 = IdempotentReplayNotice.from_dict(response.json())

        return response_208

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: CredentialIssueRequest,
    idempotency_key: str | Unset = UNSET,
) -> Credential | IdempotentReplayNotice:
    """Create a personal token

     Creates a personal token for the caller, or for another user when an administrator names one. The
    kind comes from the route: a Kind in the body other than Personal is refused with the route that
    creates it. The value is returned once and can be revealed later. Needs an elevated session
    (ElevationRequired), whatever the client.

    Args:
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (CredentialIssueRequest):

    """

    return client.call(
        _get_kwargs(
            body=body,
            idempotency_key=idempotency_key,
        ),
        _parse_response,
    )


async def asyncio(
    *,
    client: ArmadaClient,
    body: CredentialIssueRequest,
    idempotency_key: str | Unset = UNSET,
) -> Credential | IdempotentReplayNotice:
    """Create a personal token

     Creates a personal token for the caller, or for another user when an administrator names one. The
    kind comes from the route: a Kind in the body other than Personal is refused with the route that
    creates it. The value is returned once and can be revealed later. Needs an elevated session
    (ElevationRequired), whatever the client.

    Args:
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (CredentialIssueRequest):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
            idempotency_key=idempotency_key,
        ),
        _parse_response,
    )
