from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.finding import Finding
from ...models.finding_verify_request import FindingVerifyRequest
from ...models.idempotent_replay_notice import IdempotentReplayNotice
from ...types import UNSET, Unset


def _get_kwargs(
    id: str,
    *,
    body: FindingVerifyRequest,
    idempotency_key: str | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}
    if not isinstance(idempotency_key, Unset):
        headers["Idempotency-Key"] = idempotency_key

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/findings/{id}/reopen".format(
            id=quote(str(id), safe=""),
        ),
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> Finding | IdempotentReplayNotice:
    if response.status_code == 200:
        response_200 = Finding.from_dict(response.json())

        return response_200

    if response.status_code == 208:
        response_208 = IdempotentReplayNotice.from_dict(response.json())

        return response_208

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    body: FindingVerifyRequest,
    idempotency_key: str | Unset = UNSET,
) -> Finding | IdempotentReplayNotice:
    """Object to the answer to a finding

     Needs Evidence: what is still wrong. A fixed or duplicate finding goes back to its addressee
    (Reopened). A rejected one, or a blocking one that was deferred, becomes a dispute (Disputed).

    Args:
        id (str): Finding ID (fnd_ prefix)
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (FindingVerifyRequest):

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
    body: FindingVerifyRequest,
    idempotency_key: str | Unset = UNSET,
) -> Finding | IdempotentReplayNotice:
    """Object to the answer to a finding

     Needs Evidence: what is still wrong. A fixed or duplicate finding goes back to its addressee
    (Reopened). A rejected one, or a blocking one that was deferred, becomes a dispute (Disputed).

    Args:
        id (str): Finding ID (fnd_ prefix)
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (FindingVerifyRequest):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
            idempotency_key=idempotency_key,
        ),
        _parse_response,
    )
