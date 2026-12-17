from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.black_box_delete_many_request import BlackBoxDeleteManyRequest
from ...models.black_box_delete_result import BlackBoxDeleteResult


def _get_kwargs(
    *,
    body: BlackBoxDeleteManyRequest,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/blackbox/delete",
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> BlackBoxDeleteResult:
    if response.status_code == 200:
        response_200 = BlackBoxDeleteResult.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: BlackBoxDeleteManyRequest,
) -> BlackBoxDeleteResult:
    """Delete black box entries

     Deletes up to 1000 entries by id (ids); ids that are missing or not visible are skipped. More than
    1000 ids is 400 CollectionLimitExceeded before anything is deleted. Tenant admins and global admins
    only.

    Args:
        body (BlackBoxDeleteManyRequest):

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
    body: BlackBoxDeleteManyRequest,
) -> BlackBoxDeleteResult:
    """Delete black box entries

     Deletes up to 1000 entries by id (ids); ids that are missing or not visible are skipped. More than
    1000 ids is 400 CollectionLimitExceeded before anything is deleted. Tenant admins and global admins
    only.

    Args:
        body (BlackBoxDeleteManyRequest):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )
