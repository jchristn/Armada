from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.cli_permission_rule import CliPermissionRule
from ...models.cli_permission_rule_input import CliPermissionRuleInput


def _get_kwargs(
    id: str,
    *,
    body: CliPermissionRuleInput,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "put",
        "url": "/api/v1/cli-permissions/rules/{id}".format(
            id=quote(str(id), safe=""),
        ),
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> CliPermissionRule:
    if response.status_code == 200:
        response_200 = CliPermissionRule.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    body: CliPermissionRuleInput,
) -> CliPermissionRule:
    """Update a CLI permission rule

     Updates the pattern, action, and description of a rule (admins of the rule's tenant; rules for every
    tenant need a global admin). Scope and target are fixed; delete and recreate to change them.

    Args:
        id (str): Rule ID (cpl_ prefix)
        body (CliPermissionRuleInput):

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
    body: CliPermissionRuleInput,
) -> CliPermissionRule:
    """Update a CLI permission rule

     Updates the pattern, action, and description of a rule (admins of the rule's tenant; rules for every
    tenant need a global admin). Scope and target are fixed; delete and recreate to change them.

    Args:
        id (str): Rule ID (cpl_ prefix)
        body (CliPermissionRuleInput):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
        ),
        _parse_response,
    )
