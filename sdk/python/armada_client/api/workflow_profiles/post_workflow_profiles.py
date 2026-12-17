from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.workflow_profile import WorkflowProfile
from ...models.workflow_profile_input import WorkflowProfileInput


def _get_kwargs(
    *,
    body: WorkflowProfileInput,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/workflow-profiles",
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> WorkflowProfile:
    if response.status_code == 201:
        response_201 = WorkflowProfile.from_dict(response.json())

        return response_201

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: WorkflowProfileInput,
) -> WorkflowProfile:
    """Create a workflow profile

     Creates a tenant-scoped workflow profile used to run builds, tests, release helpers, and deploy
    checks.

    Args:
        body (WorkflowProfileInput):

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
    body: WorkflowProfileInput,
) -> WorkflowProfile:
    """Create a workflow profile

     Creates a tenant-scoped workflow profile used to run builds, tests, release helpers, and deploy
    checks.

    Args:
        body (WorkflowProfileInput):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )
