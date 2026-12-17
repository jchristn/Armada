from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.auto_land_decision import AutoLandDecision


def _get_kwargs(
    id: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/missions/{id}/evaluate-autoland".format(
            id=quote(str(id), safe=""),
        ),
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> AutoLandDecision:
    if response.status_code == 200:
        response_200 = AutoLandDecision.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
) -> AutoLandDecision:
    """Dry-run the auto-land predicate for a mission

     Evaluates the vessel's auto-land rules against this mission's captured diff without landing it,
    returning whether it would auto-land and, if not, the hold reason.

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
) -> AutoLandDecision:
    """Dry-run the auto-land predicate for a mission

     Evaluates the vessel's auto-land rules against this mission's captured diff without landing it,
    returning whether it would auto-land and, if not, the hold reason.

    Args:
        id (str): Mission ID (msn_ prefix)

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )
