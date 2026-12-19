from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.budget import Budget
from ...models.budget_request import BudgetRequest
from ...models.idempotent_replay_notice import IdempotentReplayNotice
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    body: BudgetRequest,
    idempotency_key: str | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}
    if not isinstance(idempotency_key, Unset):
        headers["Idempotency-Key"] = idempotency_key

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/budgets",
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> Budget | IdempotentReplayNotice:
    if response.status_code == 200:
        response_200 = Budget.from_dict(response.json())

        return response_200

    if response.status_code == 201:
        response_201 = Budget.from_dict(response.json())

        return response_201

    if response.status_code == 208:
        response_208 = IdempotentReplayNotice.from_dict(response.json())

        return response_208

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: BudgetRequest,
    idempotency_key: str | Unset = UNSET,
) -> Budget | IdempotentReplayNotice:
    """Set a budget

     Sets a limit on what an employee, a subtree, a root lineage or the tenant uses in a period. Armada
    has no budget until a person sets one and suggests no figure. Measure is Tokens, Cost (US dollars,
    an estimate where the vendor reports no cost) or Allowance (percent of a runtime login's usage
    window, with LoginId). Period is Day, Week, Month or Total, and for Allowance FiveHours or Week.
    Action is Warn (one notice in the period) or Freeze (holds the scope until a person releases it; a
    release allows the same amount again). A budget with the same scope, measure, login, period and
    action gets the new limit (200); otherwise one is created (201). It takes a signed-in person
    (PersonOnly) who may release a freeze of that scope.

    Args:
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (BudgetRequest):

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
    body: BudgetRequest,
    idempotency_key: str | Unset = UNSET,
) -> Budget | IdempotentReplayNotice:
    """Set a budget

     Sets a limit on what an employee, a subtree, a root lineage or the tenant uses in a period. Armada
    has no budget until a person sets one and suggests no figure. Measure is Tokens, Cost (US dollars,
    an estimate where the vendor reports no cost) or Allowance (percent of a runtime login's usage
    window, with LoginId). Period is Day, Week, Month or Total, and for Allowance FiveHours or Week.
    Action is Warn (one notice in the period) or Freeze (holds the scope until a person releases it; a
    release allows the same amount again). A budget with the same scope, measure, login, period and
    action gets the new limit (200); otherwise one is created (201). It takes a signed-in person
    (PersonOnly) who may release a freeze of that scope.

    Args:
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (BudgetRequest):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
            idempotency_key=idempotency_key,
        ),
        _parse_response,
    )
