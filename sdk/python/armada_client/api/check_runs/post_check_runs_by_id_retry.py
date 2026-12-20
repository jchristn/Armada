from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.check_run import CheckRun
from ...models.idempotent_replay_notice import IdempotentReplayNotice
from ...types import UNSET, Unset


def _get_kwargs(
    id: str,
    *,
    idempotency_key: str | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}
    if not isinstance(idempotency_key, Unset):
        headers["Idempotency-Key"] = idempotency_key

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/check-runs/{id}/retry".format(
            id=quote(str(id), safe=""),
        ),
    }

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> CheckRun | IdempotentReplayNotice:
    if response.status_code == 201:
        response_201 = CheckRun.from_dict(response.json())

        return response_201

    if response.status_code == 208:
        response_208 = IdempotentReplayNotice.from_dict(response.json())

        return response_208

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    idempotency_key: str | Unset = UNSET,
) -> CheckRun | IdempotentReplayNotice:
    """Retry a check run

     Re-executes a prior check run using the same resolved command and scope. Running again a command
    that was an override runs a command the caller chose. The act of a signed-in person with an
    elevation, at the Admiral and not through the remote-access Proxy: a token is refused (403
    PersonOnly, ElevationRequired or AccountHeld). On the Admiral's own host, while it holds more than
    one tenant, server admins only (403 AdmiralHostAdminOnly).

    Args:
        id (str): Check run ID (chk_ prefix)
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.

    """

    return client.call(
        _get_kwargs(
            id=id,
            idempotency_key=idempotency_key,
        ),
        _parse_response,
    )


async def asyncio(
    id: str,
    *,
    client: ArmadaClient,
    idempotency_key: str | Unset = UNSET,
) -> CheckRun | IdempotentReplayNotice:
    """Retry a check run

     Re-executes a prior check run using the same resolved command and scope. Running again a command
    that was an override runs a command the caller chose. The act of a signed-in person with an
    elevation, at the Admiral and not through the remote-access Proxy: a token is refused (403
    PersonOnly, ElevationRequired or AccountHeld). On the Admiral's own host, while it holds more than
    one tenant, server admins only (403 AdmiralHostAdminOnly).

    Args:
        id (str): Check run ID (chk_ prefix)
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            idempotency_key=idempotency_key,
        ),
        _parse_response,
    )
