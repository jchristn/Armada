from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.workflow_profile_input import WorkflowProfileInput
from ...models.workflow_profile_validation_result import WorkflowProfileValidationResult


def _get_kwargs(
    *,
    body: WorkflowProfileInput,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/workflow-profiles/validate",
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> WorkflowProfileValidationResult:
    if response.status_code == 200:
        response_200 = WorkflowProfileValidationResult.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: WorkflowProfileInput,
) -> WorkflowProfileValidationResult:
    """Validate a workflow profile

     Validates a workflow-profile definition and previews the resolved command set and available check
    types.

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
) -> WorkflowProfileValidationResult:
    """Validate a workflow profile

     Validates a workflow-profile definition and previews the resolved command set and available check
    types.

    Args:
        body (WorkflowProfileInput):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )
