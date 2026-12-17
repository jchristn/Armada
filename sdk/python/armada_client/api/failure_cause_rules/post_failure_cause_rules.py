from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.failure_cause_rule import FailureCauseRule
from ...models.failure_cause_rule_input import FailureCauseRuleInput


def _get_kwargs(
    *,
    body: FailureCauseRuleInput,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/failure-cause-rules",
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> FailureCauseRule:
    if response.status_code == 201:
        response_201 = FailureCauseRule.from_dict(response.json())

        return response_201

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: FailureCauseRuleInput,
) -> FailureCauseRule:
    """Create a failure-cause rule

     Creates a rule from name, description, priority, enabled, match and cause. A global admin may set
    tenantId (omit for every tenant); anyone else creates a rule for their own tenant. isBuiltIn is
    always false. 400 when the rule is invalid (no name, a name over 200 characters, no match criterion,
    cause None, or an invalid textPattern regular expression); 409 when the tenant already has a rule
    with that name.

    Args:
        body (FailureCauseRuleInput):

    """

    return client.call(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )


async def asyncio(
    *,
    client: ArmadaClient,
    body: FailureCauseRuleInput,
) -> FailureCauseRule:
    """Create a failure-cause rule

     Creates a rule from name, description, priority, enabled, match and cause. A global admin may set
    tenantId (omit for every tenant); anyone else creates a rule for their own tenant. isBuiltIn is
    always false. 400 when the rule is invalid (no name, a name over 200 characters, no match criterion,
    cause None, or an invalid textPattern regular expression); 409 when the tenant already has a rule
    with that name.

    Args:
        body (FailureCauseRuleInput):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )
