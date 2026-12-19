from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.insight_definition import InsightDefinition


def _get_kwargs() -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/insights/definitions",
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> list[InsightDefinition]:
    if response.status_code == 200:
        response_200 = []
        _response_200 = response.json()
        for response_200_item_data in _response_200:
            response_200_item = InsightDefinition.from_dict(response_200_item_data)

            response_200.append(response_200_item)

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
) -> list[InsightDefinition]:
    """List the Insights definitions

     What every Insights value means: its name, its text, what its numerator and denominator count, its
    kind and unit, whether more is better, the tables it is counted from and the filters it takes.
    docs/INSIGHTS.md has the same words.

    """

    return client.call(_get_kwargs(), _parse_response)


async def asyncio(
    *,
    client: ArmadaClient,
) -> list[InsightDefinition]:
    """List the Insights definitions

     What every Insights value means: its name, its text, what its numerator and denominator count, its
    kind and unit, whether more is better, the tables it is counted from and the filters it takes.
    docs/INSIGHTS.md has the same words.

    """

    return await client.call_async(_get_kwargs(), _parse_response)
