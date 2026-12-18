from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.idempotent_replay_notice import IdempotentReplayNotice
from ...models.model_alert_apply_request import ModelAlertApplyRequest
from ...models.model_alert_apply_result import ModelAlertApplyResult
from ...types import UNSET, Unset


def _get_kwargs(
    id: str,
    *,
    body: ModelAlertApplyRequest,
    idempotency_key: str | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}
    if not isinstance(idempotency_key, Unset):
        headers["Idempotency-Key"] = idempotency_key

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/model-alerts/{id}/apply".format(
            id=quote(str(id), safe=""),
        ),
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> IdempotentReplayNotice | ModelAlertApplyResult:
    if response.status_code == 200:
        response_200 = ModelAlertApplyResult.from_dict(response.json())

        return response_200

    if response.status_code == 208:
        response_208 = IdempotentReplayNotice.from_dict(response.json())

        return response_208

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    body: ModelAlertApplyRequest,
    idempotency_key: str | Unset = UNSET,
) -> IdempotentReplayNotice | ModelAlertApplyResult:
    """Apply a model alert suggested action

     Applies one suggested action, only now and only this one: MoveDown moves the employee captain
    priority entries that select only this profile's captains to the bottom; RemoveFromEmployee removes
    them and clears the default captain when it is on this profile (both through the employee update);
    Reevaluate starts a Quick Evaluate of a captain on this profile within the evaluation budgets;
    Ignore hides the alert for Days (1-365, default 7); CompactTemplate is unavailable (no prompt
    variant per profile and employee). The result is recorded on the alert. The alert is resolved before
    the body is validated. 400 for a missing, unknown or unavailable action; 403 unless a tenant admin
    of the alert's tenant or a global admin; 404 when the alert does not exist or belongs to another
    tenant.

    Args:
        id (str): Model alert ID (mal_ prefix)
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (ModelAlertApplyRequest):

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
    body: ModelAlertApplyRequest,
    idempotency_key: str | Unset = UNSET,
) -> IdempotentReplayNotice | ModelAlertApplyResult:
    """Apply a model alert suggested action

     Applies one suggested action, only now and only this one: MoveDown moves the employee captain
    priority entries that select only this profile's captains to the bottom; RemoveFromEmployee removes
    them and clears the default captain when it is on this profile (both through the employee update);
    Reevaluate starts a Quick Evaluate of a captain on this profile within the evaluation budgets;
    Ignore hides the alert for Days (1-365, default 7); CompactTemplate is unavailable (no prompt
    variant per profile and employee). The result is recorded on the alert. The alert is resolved before
    the body is validated. 400 for a missing, unknown or unavailable action; 403 unless a tenant admin
    of the alert's tenant or a global admin; 404 when the alert does not exist or belongs to another
    tenant.

    Args:
        id (str): Model alert ID (mal_ prefix)
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (ModelAlertApplyRequest):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
            idempotency_key=idempotency_key,
        ),
        _parse_response,
    )
