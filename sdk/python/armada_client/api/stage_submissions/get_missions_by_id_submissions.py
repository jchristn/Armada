from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.stage_submission import StageSubmission


def _get_kwargs(
    id: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/missions/{id}/submissions".format(
            id=quote(str(id), safe=""),
        ),
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> list[StageSubmission]:
    if response.status_code == 200:
        response_200 = []
        _response_200 = response.json()
        for response_200_item_data in _response_200:
            response_200_item = StageSubmission.from_dict(response_200_item_data)

            response_200.append(response_200_item)

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
) -> list[StageSubmission]:
    """List a mission's stage submissions

     The newest 200 plans, verdicts or results the mission's captains submitted through
    armada_submit_plan, armada_submit_verdict or armada_submit_result, newest first, with attempt id,
    source (Mcp or Native) and the typed submission. The latest submission of an attempt decided that
    attempt. A global admin sees every tenant, everyone else their own tenant; a captain session sees
    its own voyage. 404 when the mission does not exist or is out of scope.

    Args:
        id (str): Mission ID (msn_ prefix)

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
) -> list[StageSubmission]:
    """List a mission's stage submissions

     The newest 200 plans, verdicts or results the mission's captains submitted through
    armada_submit_plan, armada_submit_verdict or armada_submit_result, newest first, with attempt id,
    source (Mcp or Native) and the typed submission. The latest submission of an attempt decided that
    attempt. A global admin sees every tenant, everyone else their own tenant; a captain session sees
    its own voyage. 404 when the mission does not exist or is out of scope.

    Args:
        id (str): Mission ID (msn_ prefix)

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )
