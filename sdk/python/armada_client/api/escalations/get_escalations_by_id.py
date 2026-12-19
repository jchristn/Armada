from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.escalation_detail import EscalationDetail


def _get_kwargs(
    id: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/escalations/{id}".format(
            id=quote(str(id), safe=""),
        ),
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> EscalationDetail:
    if response.status_code == 200:
        response_200 = EscalationDetail.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
) -> EscalationDetail:
    """Get an escalation

     Returns an escalation with its history, oldest step first, at most 100 steps: raised, passed up,
    timed out, answered.

    Args:
        id (str): Escalation ID (esc_ prefix)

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
) -> EscalationDetail:
    """Get an escalation

     Returns an escalation with its history, oldest step first, at most 100 steps: raised, passed up,
    timed out, answered.

    Args:
        id (str): Escalation ID (esc_ prefix)

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )
