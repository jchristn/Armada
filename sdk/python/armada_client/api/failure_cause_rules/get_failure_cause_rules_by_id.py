from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.failure_cause_rule import FailureCauseRule


def _get_kwargs(
    id: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/failure-cause-rules/{id}".format(
            id=quote(str(id), safe=""),
        ),
    }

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
) -> FailureCauseRule:
    """Get a failure-cause rule

     404 when the rule does not exist or belongs to another tenant.

    Args:
        id (str): Rule ID (fcr_ prefix)

    """

    return client.call(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )


async def asyncio(
    id: str,
    *,
    client: ArmadaClient,
) -> FailureCauseRule:
    """Get a failure-cause rule

     404 when the rule does not exist or belongs to another tenant.

    Args:
        id (str): Rule ID (fcr_ prefix)

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )
