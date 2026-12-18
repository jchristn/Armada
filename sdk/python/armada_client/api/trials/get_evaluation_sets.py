from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.evaluation_set_approval import EvaluationSetApproval


def _get_kwargs() -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/evaluation-sets",
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> list[EvaluationSetApproval]:
    if response.status_code == 200:
        response_200 = []
        _response_200 = response.json()
        for response_200_item_data in _response_200:
            response_200_item = EvaluationSetApproval.from_dict(response_200_item_data)

            response_200.append(response_200_item)

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
) -> list[EvaluationSetApproval]:
    """List evaluation sets

    The battery packs a person approved to judge retunes in the caller's tenant, newest first.

    """

    return client.call(_get_kwargs(), _parse_response)


async def asyncio(
    *,
    client: ArmadaClient,
) -> list[EvaluationSetApproval]:
    """List evaluation sets

    The battery packs a person approved to judge retunes in the caller's tenant, newest first.

    """

    return await client.call_async(_get_kwargs(), _parse_response)
