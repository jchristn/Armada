from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.idempotent_replay_notice import IdempotentReplayNotice
from ...models.vessel_scaffold_request_input import VesselScaffoldRequestInput
from ...models.vessel_scaffold_result import VesselScaffoldResult
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    body: VesselScaffoldRequestInput,
    idempotency_key: str | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}
    if not isinstance(idempotency_key, Unset):
        headers["Idempotency-Key"] = idempotency_key

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/vessels/scaffold",
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> IdempotentReplayNotice | VesselScaffoldResult:
    if response.status_code == 201:
        response_201 = VesselScaffoldResult.from_dict(response.json())

        return response_201

    if response.status_code == 202:
        response_202 = VesselScaffoldResult.from_dict(response.json())

        return response_202

    if response.status_code == 208:
        response_208 = IdempotentReplayNotice.from_dict(response.json())

        return response_208

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: VesselScaffoldRequestInput,
    idempotency_key: str | Unset = UNSET,
) -> IdempotentReplayNotice | VesselScaffoldResult:
    """Scaffold a vessel

     Starts a new project: the Admiral writes the first version of a repository from a template directory
    it offers (Template) or from nothing, creates the repository under Account with Visibility using its
    own credential (GitHub, or bare repositories under Scaffolding.LocalRepositoryRoot), pushes the
    first commit and registers it as a vessel in FleetId. With Instructions a mission writes the
    repository first, and it is created when the mission completes. A tenant admin may call it. 201 with
    the vessel, 202 when a mission writes it first, 400 with the problems when it cannot be done.

    Args:
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (VesselScaffoldRequestInput):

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
    body: VesselScaffoldRequestInput,
    idempotency_key: str | Unset = UNSET,
) -> IdempotentReplayNotice | VesselScaffoldResult:
    """Scaffold a vessel

     Starts a new project: the Admiral writes the first version of a repository from a template directory
    it offers (Template) or from nothing, creates the repository under Account with Visibility using its
    own credential (GitHub, or bare repositories under Scaffolding.LocalRepositoryRoot), pushes the
    first commit and registers it as a vessel in FleetId. With Instructions a mission writes the
    repository first, and it is created when the mission completes. A tenant admin may call it. 201 with
    the vessel, 202 when a mission writes it first, 400 with the problems when it cannot be done.

    Args:
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (VesselScaffoldRequestInput):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
            idempotency_key=idempotency_key,
        ),
        _parse_response,
    )
