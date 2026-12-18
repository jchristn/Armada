from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.black_box_recovery_run_request import BlackBoxRecoveryRunRequest
from ...models.black_box_recovery_run_result import BlackBoxRecoveryRunResult
from ...models.idempotent_replay_notice import IdempotentReplayNotice
from ...types import UNSET, Unset


def _get_kwargs(
    id: str,
    path_id: str,
    *,
    body: BlackBoxRecoveryRunRequest | Unset = UNSET,
    idempotency_key: str | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}
    if not isinstance(idempotency_key, Unset):
        headers["Idempotency-Key"] = idempotency_key

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/blackbox/{id}/recovery/{path_id}".format(
            id=quote(str(id), safe=""),
            path_id=quote(str(path_id), safe=""),
        ),
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> BlackBoxRecoveryRunResult | IdempotentReplayNotice:
    if response.status_code == 200:
        response_200 = BlackBoxRecoveryRunResult.from_dict(response.json())

        return response_200

    if response.status_code == 208:
        response_208 = IdempotentReplayNotice.from_dict(response.json())

        return response_208

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    path_id: str,
    *,
    client: ArmadaClient,
    body: BlackBoxRecoveryRunRequest | Unset = UNSET,
    idempotency_key: str | Unset = UNSET,
) -> BlackBoxRecoveryRunResult | IdempotentReplayNotice:
    """Run a recovery path of a black box entry

     Runs one recovery path recorded in the entry's analysis; never a free-form command. dryRun defaults
    to true and returns the plan (each step's tool and arguments) and a confirmToken that expires in 10
    minutes and binds the entry, the path and the mission's current version. The real run (dryRun false)
    requires that token and, for a path marked dataLossRisk, acknowledgeDataLoss true; each step is
    authorized as if the caller had called that tool directly. Every dry run and run is noted on the
    entry (authorKind, default Operator) and emits blackbox.recovery_run. A token is single use and is
    refused when expired, for another entry, path or caller, or when the mission or the plan changed
    since the dry run: 409 BlackBoxConfirmationRequired asks for a new dry run. 403 when the caller may
    not call a step's tool; 400 when the path names an unsupported tool or another subject; 404 for an
    unknown path.

    Args:
        id (str): Black box entry ID (bbx_ prefix)
        path_id (str): Recovery path ID from the entry's analysis (for example bbx-land-001.stash-
            retry)
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (BlackBoxRecoveryRunRequest | Unset):

    """

    return client.call(
        _get_kwargs(
            id=id,
            path_id=path_id,
            body=body,
            idempotency_key=idempotency_key,
        ),
        _parse_response,
    )


async def asyncio(
    id: str,
    path_id: str,
    *,
    client: ArmadaClient,
    body: BlackBoxRecoveryRunRequest | Unset = UNSET,
    idempotency_key: str | Unset = UNSET,
) -> BlackBoxRecoveryRunResult | IdempotentReplayNotice:
    """Run a recovery path of a black box entry

     Runs one recovery path recorded in the entry's analysis; never a free-form command. dryRun defaults
    to true and returns the plan (each step's tool and arguments) and a confirmToken that expires in 10
    minutes and binds the entry, the path and the mission's current version. The real run (dryRun false)
    requires that token and, for a path marked dataLossRisk, acknowledgeDataLoss true; each step is
    authorized as if the caller had called that tool directly. Every dry run and run is noted on the
    entry (authorKind, default Operator) and emits blackbox.recovery_run. A token is single use and is
    refused when expired, for another entry, path or caller, or when the mission or the plan changed
    since the dry run: 409 BlackBoxConfirmationRequired asks for a new dry run. 403 when the caller may
    not call a step's tool; 400 when the path names an unsupported tool or another subject; 404 for an
    unknown path.

    Args:
        id (str): Black box entry ID (bbx_ prefix)
        path_id (str): Recovery path ID from the entry's analysis (for example bbx-land-001.stash-
            retry)
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (BlackBoxRecoveryRunRequest | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            path_id=path_id,
            body=body,
            idempotency_key=idempotency_key,
        ),
        _parse_response,
    )
