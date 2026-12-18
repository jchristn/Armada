from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.harbor import Harbor
from ...models.harbor_input import HarborInput
from ...models.idempotent_replay_notice import IdempotentReplayNotice
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    body: HarborInput,
    idempotency_key: str | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}
    if not isinstance(idempotency_key, Unset):
        headers["Idempotency-Key"] = idempotency_key

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/harbors",
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> Harbor | IdempotentReplayNotice:
    if response.status_code == 201:
        response_201 = Harbor.from_dict(response.json())

        return response_201

    if response.status_code == 208:
        response_208 = IdempotentReplayNotice.from_dict(response.json())

        return response_208

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: HarborInput,
    idempotency_key: str | Unset = UNSET,
) -> Harbor | IdempotentReplayNotice:
    """[Experimental] Register a Harbor

     Pre-registers a Harbor. A Harbor also self-registers on first handshake. Capabilities may hold at
    most 256 entries (400 with Data.Code CollectionLimitExceeded otherwise).

    Args:
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (HarborInput):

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
    body: HarborInput,
    idempotency_key: str | Unset = UNSET,
) -> Harbor | IdempotentReplayNotice:
    """[Experimental] Register a Harbor

     Pre-registers a Harbor. A Harbor also self-registers on first handshake. Capabilities may hold at
    most 256 entries (400 with Data.Code CollectionLimitExceeded otherwise).

    Args:
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (HarborInput):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
            idempotency_key=idempotency_key,
        ),
        _parse_response,
    )
