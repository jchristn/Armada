from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.propagation import Propagation
from ...models.propagation_open_request import PropagationOpenRequest


def _get_kwargs(
    *,
    body: PropagationOpenRequest,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/propagations",
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> Propagation:
    if response.status_code == 201:
        response_201 = Propagation.from_dict(response.json())

        return response_201

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: PropagationOpenRequest,
) -> Propagation:
    """Open dependent updates

     Tenant admins. Opens the updates of the repositories that use what a shipped release published: in
    dependency order, in batches, all counted on one lineage root. Repositories that need each other,
    and those whose pipeline publishes, are left for a person. An update never releases its repository:
    that takes a release approval of its own. A release has one propagation, so asking again returns it.

    Args:
        body (PropagationOpenRequest):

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
    body: PropagationOpenRequest,
) -> Propagation:
    """Open dependent updates

     Tenant admins. Opens the updates of the repositories that use what a shipped release published: in
    dependency order, in batches, all counted on one lineage root. Repositories that need each other,
    and those whose pipeline publishes, are left for a person. An update never releases its repository:
    that takes a release approval of its own. A release has one propagation, so asking again returns it.

    Args:
        body (PropagationOpenRequest):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )
