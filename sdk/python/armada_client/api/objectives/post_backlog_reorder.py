from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.objective_reorder_request import ObjectiveReorderRequest
from ...models.objective_reorder_result import ObjectiveReorderResult


def _get_kwargs(
    *,
    body: ObjectiveReorderRequest,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/backlog/reorder",
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> ObjectiveReorderResult:
    if response.status_code == 200:
        response_200 = ObjectiveReorderResult.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: ObjectiveReorderRequest,
) -> ObjectiveReorderResult:
    """Reorder backlog items

     Applies 1 to 1000 explicit backlog rank updates using backlog terminology (more is 400
    CollectionLimitExceeded). Returns the number updated and each item id with its new rank, ordered by
    rank.

    Args:
        body (ObjectiveReorderRequest):

    """

    return client.call(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )


async def asyncio(
    *,
    client: ArmadaClient,
    body: ObjectiveReorderRequest,
) -> ObjectiveReorderResult:
    """Reorder backlog items

     Applies 1 to 1000 explicit backlog rank updates using backlog terminology (more is 400
    CollectionLimitExceeded). Returns the number updated and each item id with its new rank, ordered by
    rank.

    Args:
        body (ObjectiveReorderRequest):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )
