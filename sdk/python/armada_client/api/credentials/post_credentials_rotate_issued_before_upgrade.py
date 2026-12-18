from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.credential_rotation import CredentialRotation
from ...models.idempotent_replay_notice import IdempotentReplayNotice
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    idempotency_key: str | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}
    if not isinstance(idempotency_key, Unset):
        headers["Idempotency-Key"] = idempotency_key

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/credentials/rotate-issued-before-upgrade",
    }

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> CredentialRotation | IdempotentReplayNotice:
    if response.status_code == 200:
        response_200 = CredentialRotation.from_dict(response.json())

        return response_200

    if response.status_code == 208:
        response_208 = IdempotentReplayNotice.from_dict(response.json())

        return response_208

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    idempotency_key: str | Unset = UNSET,
) -> CredentialRotation | IdempotentReplayNotice:
    """Replace every token issued before 2.0

     Tenant admins. Replaces the value of every token a 1.x release issued, because a copy of a 1.x
    database holds those values in the clear. The old values stop working at once. The answer names the
    credentials; read the new values with reveal. Needs an elevated session.

    Args:
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.

    """

    return client.call(
        _get_kwargs(
            idempotency_key=idempotency_key,
        ),
        _parse_response,
    )


async def asyncio(
    *,
    client: ArmadaClient,
    idempotency_key: str | Unset = UNSET,
) -> CredentialRotation | IdempotentReplayNotice:
    """Replace every token issued before 2.0

     Tenant admins. Replaces the value of every token a 1.x release issued, because a copy of a 1.x
    database holds those values in the clear. The old values stop working at once. The answer names the
    credentials; read the new values with reveal. Needs an elevated session.

    Args:
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.

    """

    return await client.call_async(
        _get_kwargs(
            idempotency_key=idempotency_key,
        ),
        _parse_response,
    )
