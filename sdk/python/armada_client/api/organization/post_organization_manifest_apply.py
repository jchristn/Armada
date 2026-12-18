from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.idempotent_replay_notice import IdempotentReplayNotice
from ...models.manifest_apply import ManifestApply
from ...models.manifest_apply_request import ManifestApplyRequest
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    body: ManifestApplyRequest,
    idempotency_key: str | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}
    if not isinstance(idempotency_key, Unset):
        headers["Idempotency-Key"] = idempotency_key

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/organization/manifest/apply",
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> IdempotentReplayNotice | ManifestApply:
    if response.status_code == 201:
        response_201 = ManifestApply.from_dict(response.json())

        return response_201

    if response.status_code == 208:
        response_208 = IdempotentReplayNotice.from_dict(response.json())

        return response_208

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: ManifestApplyRequest,
    idempotency_key: str | Unset = UNSET,
) -> IdempotentReplayNotice | ManifestApply:
    """Apply a manifest

     Hires, changes, moves and retires employees as the manifest says, with revisions of origin Manifest,
    and records the apply so that a revert undoes it. Employees left out of the file are untouched. Ends
    with a setup checklist in the order to do it. GrantAuthority grants the authority the manifest asks
    for and takes a signed-in person with an elevation (PersonOnly). A run of an employee applies what
    its own authority covers and files the rest as one request in Needs You (ProposalId). A manifest
    that does not validate is refused with 400 and Data.Code ManifestInvalid, with each error and its
    line in Data.Errors.

    Args:
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (ManifestApplyRequest):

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
    body: ManifestApplyRequest,
    idempotency_key: str | Unset = UNSET,
) -> IdempotentReplayNotice | ManifestApply:
    """Apply a manifest

     Hires, changes, moves and retires employees as the manifest says, with revisions of origin Manifest,
    and records the apply so that a revert undoes it. Employees left out of the file are untouched. Ends
    with a setup checklist in the order to do it. GrantAuthority grants the authority the manifest asks
    for and takes a signed-in person with an elevation (PersonOnly). A run of an employee applies what
    its own authority covers and files the rest as one request in Needs You (ProposalId). A manifest
    that does not validate is refused with 400 and Data.Code ManifestInvalid, with each error and its
    line in Data.Errors.

    Args:
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (ManifestApplyRequest):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
            idempotency_key=idempotency_key,
        ),
        _parse_response,
    )
