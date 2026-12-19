from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.idempotent_replay_notice import IdempotentReplayNotice
from ...models.reviewer_battery_request import ReviewerBatteryRequest
from ...models.reviewer_battery_result import ReviewerBatteryResult
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    body: ReviewerBatteryRequest | Unset = UNSET,
    idempotency_key: str | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}
    if not isinstance(idempotency_key, Unset):
        headers["Idempotency-Key"] = idempotency_key

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/battery/reviewer-runs",
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> IdempotentReplayNotice | ReviewerBatteryResult:
    if response.status_code == 200:
        response_200 = ReviewerBatteryResult.from_dict(response.json())

        return response_200

    if response.status_code == 201:
        response_201 = ReviewerBatteryResult.from_dict(response.json())

        return response_201

    if response.status_code == 208:
        response_208 = IdempotentReplayNotice.from_dict(response.json())

        return response_208

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: ReviewerBatteryRequest | Unset = UNSET,
    idempotency_key: str | Unset = UNSET,
) -> IdempotentReplayNotice | ReviewerBatteryResult:
    """Measure whether the reviewers catch defects

     Queues one battery run for each verifying employee on each captain it uses: its default captain, the
    captains its priorities name, and the captains in its track record. Each run reviews changes with
    seeded defects mixed with clean ones, and only the review tasks of the packs run. What each review
    found enters the employee's track record as its detection rate and false positive rate. Employees,
    CaptainIds and Packs narrow it; with none named it takes every verifying employee, the captains they
    use and the pack review. Preview true starts nothing and says which runs it would start. An employee
    that uses no captain by name is listed with SkippedReason. The runs use real captains and their
    model allowance, so nothing starts them but this call. Needs a global admin or a tenant admin.

    Args:
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (ReviewerBatteryRequest | Unset):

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
    body: ReviewerBatteryRequest | Unset = UNSET,
    idempotency_key: str | Unset = UNSET,
) -> IdempotentReplayNotice | ReviewerBatteryResult:
    """Measure whether the reviewers catch defects

     Queues one battery run for each verifying employee on each captain it uses: its default captain, the
    captains its priorities name, and the captains in its track record. Each run reviews changes with
    seeded defects mixed with clean ones, and only the review tasks of the packs run. What each review
    found enters the employee's track record as its detection rate and false positive rate. Employees,
    CaptainIds and Packs narrow it; with none named it takes every verifying employee, the captains they
    use and the pack review. Preview true starts nothing and says which runs it would start. An employee
    that uses no captain by name is listed with SkippedReason. The runs use real captains and their
    model allowance, so nothing starts them but this call. Needs a global admin or a tenant admin.

    Args:
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (ReviewerBatteryRequest | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
            idempotency_key=idempotency_key,
        ),
        _parse_response,
    )
