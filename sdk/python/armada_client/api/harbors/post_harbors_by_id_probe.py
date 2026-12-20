from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.harbor_probe_request import HarborProbeRequest
from ...models.host_command_result import HostCommandResult
from ...models.idempotent_replay_notice import IdempotentReplayNotice
from ...types import UNSET, Unset


def _get_kwargs(
    id: str,
    *,
    body: HarborProbeRequest | Unset = UNSET,
    idempotency_key: str | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}
    if not isinstance(idempotency_key, Unset):
        headers["Idempotency-Key"] = idempotency_key

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/harbors/{id}/probe".format(
            id=quote(str(id), safe=""),
        ),
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> HostCommandResult | IdempotentReplayNotice:
    if response.status_code == 200:
        response_200 = HostCommandResult.from_dict(response.json())

        return response_200

    if response.status_code == 208:
        response_208 = IdempotentReplayNotice.from_dict(response.json())

        return response_208

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    body: HarborProbeRequest | Unset = UNSET,
    idempotency_key: str | Unset = UNSET,
) -> HostCommandResult | IdempotentReplayNotice:
    """[Experimental] Probe a Harbor

     Runs a one-off host command (default: git --version) on a connected Harbor over its link and returns
    the result. Verifies the end-to-end server-issues-work / Harbor-replies loop. Only the Harbor's
    owner or a server admin may probe it (403 otherwise). The command must be git --version, gh
    --version, gh auth status, or --version of a runtime CLI (claude, codex, gemini, agy, cursor-agent,
    opencode, pi, mux), with WorkingDirectory empty and TimeoutMs from 1 to 60000 (400 otherwise). The
    act of a signed-in person with an elevation, at the Admiral and not through the remote-access Proxy:
    a token is refused (403 PersonOnly, ElevationRequired or AccountHeld). On the Admiral's own host,
    while it holds more than one tenant, server admins only (403 AdmiralHostAdminOnly).

    Args:
        id (str): Harbor ID (hbr_ prefix)
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (HarborProbeRequest | Unset):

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
    body: HarborProbeRequest | Unset = UNSET,
    idempotency_key: str | Unset = UNSET,
) -> HostCommandResult | IdempotentReplayNotice:
    """[Experimental] Probe a Harbor

     Runs a one-off host command (default: git --version) on a connected Harbor over its link and returns
    the result. Verifies the end-to-end server-issues-work / Harbor-replies loop. Only the Harbor's
    owner or a server admin may probe it (403 otherwise). The command must be git --version, gh
    --version, gh auth status, or --version of a runtime CLI (claude, codex, gemini, agy, cursor-agent,
    opencode, pi, mux), with WorkingDirectory empty and TimeoutMs from 1 to 60000 (400 otherwise). The
    act of a signed-in person with an elevation, at the Admiral and not through the remote-access Proxy:
    a token is refused (403 PersonOnly, ElevationRequired or AccountHeld). On the Admiral's own host,
    while it holds more than one tenant, server admins only (403 AdmiralHostAdminOnly).

    Args:
        id (str): Harbor ID (hbr_ prefix)
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (HarborProbeRequest | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
            idempotency_key=idempotency_key,
        ),
        _parse_response,
    )
