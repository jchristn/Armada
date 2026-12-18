from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.idempotent_replay_notice import IdempotentReplayNotice
from ...models.manifest_apply import ManifestApply
from ...models.manifest_revert_request import ManifestRevertRequest
from ...types import UNSET, Unset


def _get_kwargs(
    id: str,
    *,
    body: ManifestRevertRequest | Unset = UNSET,
    idempotency_key: str | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}
    if not isinstance(idempotency_key, Unset):
        headers["Idempotency-Key"] = idempotency_key

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/organization/manifest/applies/{id}/revert".format(
            id=quote(str(id), safe=""),
        ),
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> IdempotentReplayNotice | ManifestApply:
    if response.status_code == 200:
        response_200 = ManifestApply.from_dict(response.json())

        return response_200

    if response.status_code == 208:
        response_208 = IdempotentReplayNotice.from_dict(response.json())

        return response_208

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    body: ManifestRevertRequest | Unset = UNSET,
    idempotency_key: str | Unset = UNSET,
) -> IdempotentReplayNotice | ManifestApply:
    """Revert a manifest apply

     Undoes the steps of the apply that ran, last first: retires the employees it hired, rolls back the
    definitions it changed, moves employees back, revokes what it granted and restores template text. A
    step whose employee or template changed again since is left as it is, with the reason (NotReverted).
    A signed-in person only (PersonOnly). Reverting twice is a 409.

    Args:
        id (str): Manifest apply ID (mfa_ prefix)
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (ManifestRevertRequest | Unset):

    """

    return client.call(
        _get_kwargs(
            id=id,
            body=body,
            idempotency_key=idempotency_key,
        ),
        _parse_response,
    )


async def asyncio(
    id: str,
    *,
    client: ArmadaClient,
    body: ManifestRevertRequest | Unset = UNSET,
    idempotency_key: str | Unset = UNSET,
) -> IdempotentReplayNotice | ManifestApply:
    """Revert a manifest apply

     Undoes the steps of the apply that ran, last first: retires the employees it hired, rolls back the
    definitions it changed, moves employees back, revokes what it granted and restores template text. A
    step whose employee or template changed again since is left as it is, with the reason (NotReverted).
    A signed-in person only (PersonOnly). Reverting twice is a 409.

    Args:
        id (str): Manifest apply ID (mfa_ prefix)
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (ManifestRevertRequest | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
            idempotency_key=idempotency_key,
        ),
        _parse_response,
    )
