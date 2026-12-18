from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.failure_cause_rule import FailureCauseRule
from ...models.failure_cause_rule_input import FailureCauseRuleInput
from ...models.idempotent_replay_notice import IdempotentReplayNotice
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    body: FailureCauseRuleInput,
    idempotency_key: str | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}
    if not isinstance(idempotency_key, Unset):
        headers["Idempotency-Key"] = idempotency_key

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/failure-cause-rules",
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> FailureCauseRule | IdempotentReplayNotice:
    if response.status_code == 201:
        response_201 = FailureCauseRule.from_dict(response.json())

        return response_201

    if response.status_code == 208:
        response_208 = IdempotentReplayNotice.from_dict(response.json())

        return response_208

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: FailureCauseRuleInput,
    idempotency_key: str | Unset = UNSET,
) -> FailureCauseRule | IdempotentReplayNotice:
    """Create a failure-cause rule

     Creates a rule from name, description, priority, enabled, match and cause. A global admin may set
    tenantId (omit for every tenant); anyone else creates a rule for their own tenant. isBuiltIn is
    always false. 400 when the rule is invalid (no name, a name over 200 characters, no match criterion,
    cause None, or an invalid textPattern regular expression); 409 when the tenant already has a rule
    with that name.

    Args:
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (FailureCauseRuleInput):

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
    body: FailureCauseRuleInput,
    idempotency_key: str | Unset = UNSET,
) -> FailureCauseRule | IdempotentReplayNotice:
    """Create a failure-cause rule

     Creates a rule from name, description, priority, enabled, match and cause. A global admin may set
    tenantId (omit for every tenant); anyone else creates a rule for their own tenant. isBuiltIn is
    always false. 400 when the rule is invalid (no name, a name over 200 characters, no match criterion,
    cause None, or an invalid textPattern regular expression); 409 when the tenant already has a rule
    with that name.

    Args:
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (FailureCauseRuleInput):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
            idempotency_key=idempotency_key,
        ),
        _parse_response,
    )
