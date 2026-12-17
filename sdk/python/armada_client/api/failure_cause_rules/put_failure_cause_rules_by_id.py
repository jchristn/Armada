from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.failure_cause_rule import FailureCauseRule
from ...models.failure_cause_rule_input import FailureCauseRuleInput


def _get_kwargs(
    id: str,
    *,
    body: FailureCauseRuleInput,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "put",
        "url": "/api/v1/failure-cause-rules/{id}".format(
            id=quote(str(id), safe=""),
        ),
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> FailureCauseRule:
    if response.status_code == 200:
        response_200 = FailureCauseRule.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    body: FailureCauseRuleInput,
) -> FailureCauseRule:
    """Update a failure-cause rule

     Replaces the name, description, priority, enabled, match and cause of a rule; tenantId and isBuiltIn
    are fixed. Rules for every tenant and built-in rules need a global admin (403 otherwise). An edited
    built-in rule is never overwritten when the Admiral seeds the built-ins. 400 when the result is
    invalid; 409 for a duplicate name.

    Args:
        id (str): Rule ID (fcr_ prefix)
        body (FailureCauseRuleInput):

    """

    return client.call(
        _get_kwargs(
            id=id,
            body=body,
        ),
        _parse_response,
    )


async def asyncio(
    id: str,
    *,
    client: ArmadaClient,
    body: FailureCauseRuleInput,
) -> FailureCauseRule:
    """Update a failure-cause rule

     Replaces the name, description, priority, enabled, match and cause of a rule; tenantId and isBuiltIn
    are fixed. Rules for every tenant and built-in rules need a global admin (403 otherwise). An edited
    built-in rule is never overwritten when the Admiral seeds the built-ins. 400 when the result is
    invalid; 409 for a duplicate name.

    Args:
        id (str): Rule ID (fcr_ prefix)
        body (FailureCauseRuleInput):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
        ),
        _parse_response,
    )
