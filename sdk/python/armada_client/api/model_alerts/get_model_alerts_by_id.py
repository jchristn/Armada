from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.model_alert import ModelAlert


def _get_kwargs(
    id: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/model-alerts/{id}".format(
            id=quote(str(id), safe=""),
        ),
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> ModelAlert:
    if response.status_code == 200:
        response_200 = ModelAlert.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
) -> ModelAlert:
    """Get a model alert

     One model alert with its counts, applied-action record and suggested actions (MoveDown,
    RemoveFromEmployee, CompactTemplate, Reevaluate, Ignore), each with availability and the reason when
    unavailable. 404 when the alert does not exist or belongs to another tenant.

    Args:
        id (str): Model alert ID (mal_ prefix)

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
) -> ModelAlert:
    """Get a model alert

     One model alert with its counts, applied-action record and suggested actions (MoveDown,
    RemoveFromEmployee, CompactTemplate, Reevaluate, Ignore), each with availability and the reason when
    unavailable. 404 when the alert does not exist or belongs to another tenant.

    Args:
        id (str): Model alert ID (mal_ prefix)

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )
