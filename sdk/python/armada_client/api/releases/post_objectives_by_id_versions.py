from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.objective_version_approval import ObjectiveVersionApproval
from ...models.objective_version_request import ObjectiveVersionRequest


def _get_kwargs(
    id: str,
    *,
    body: ObjectiveVersionRequest,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/objectives/{id}/versions".format(
            id=quote(str(id), safe=""),
        ),
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> ObjectiveVersionApproval:
    if response.status_code == 201:
        response_201 = ObjectiveVersionApproval.from_dict(response.json())

        return response_201

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    body: ObjectiveVersionRequest,
) -> ObjectiveVersionApproval:
    """Let an objective write a version

     A person's act from an elevated session. The missions of the objective may then change the version
    of their repository to exactly this number.

    Args:
        id (str): Objective ID (obj_ prefix)
        body (ObjectiveVersionRequest):

    """

    return client.call(
        _get_kwargs(
            id=id,
            body=body,
        ),
        _parse_response,
    )


async def asyncio(
    id: str,
    *,
    client: ArmadaClient,
    body: ObjectiveVersionRequest,
) -> ObjectiveVersionApproval:
    """Let an objective write a version

     A person's act from an elevated session. The missions of the objective may then change the version
    of their repository to exactly this number.

    Args:
        id (str): Objective ID (obj_ prefix)
        body (ObjectiveVersionRequest):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
        ),
        _parse_response,
    )
