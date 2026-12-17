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
        "method": "post",
        "url": "/api/v1/stage-outcomes/{id}/rule".format(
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
    """Draft a failure-cause rule from a stage outcome

     Returns an unsaved failure-cause rule prefilled from the outcome: its cause, its tenant, priority 5
    (ahead of the built-in rules), and a match on its failure kind, runtime failure kind, stage-check
    status and reason, disposition and employee. Nothing is stored: edit the draft and POST it to
    /api/v1/failure-cause-rules. 409 when the outcome has no cause (None).

    Args:
        id (str): Outcome ID (sto_ prefix)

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
    """Draft a failure-cause rule from a stage outcome

     Returns an unsaved failure-cause rule prefilled from the outcome: its cause, its tenant, priority 5
    (ahead of the built-in rules), and a match on its failure kind, runtime failure kind, stage-check
    status and reason, disposition and employee. Nothing is stored: edit the draft and POST it to
    /api/v1/failure-cause-rules. 409 when the outcome has no cause (None).

    Args:
        id (str): Outcome ID (sto_ prefix)

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )
