from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.objective_version_approval import ObjectiveVersionApproval


def _get_kwargs(
    id: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/objectives/{id}/versions".format(
            id=quote(str(id), safe=""),
        ),
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> list[ObjectiveVersionApproval]:
    if response.status_code == 200:
        response_200 = []
        _response_200 = response.json()
        for response_200_item_data in _response_200:
            response_200_item = ObjectiveVersionApproval.from_dict(response_200_item_data)

            response_200.append(response_200_item)

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
) -> list[ObjectiveVersionApproval]:
    """List the versions an objective may write

     The version numbers a person approved for the work of an objective. Any other change of a version
    outside a release stops its mission.

    Args:
        id (str): Objective ID (obj_ prefix)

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
) -> list[ObjectiveVersionApproval]:
    """List the versions an objective may write

     The version numbers a person approved for the work of an objective. Any other change of a version
    outside a release stops its mission.

    Args:
        id (str): Objective ID (obj_ prefix)

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )
