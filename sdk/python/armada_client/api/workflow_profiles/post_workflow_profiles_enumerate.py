from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.enumeration_result_of_workflow_profile import EnumerationResultOfWorkflowProfile
from ...models.workflow_profile_query import WorkflowProfileQuery
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    body: WorkflowProfileQuery | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/workflow-profiles/enumerate",
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> EnumerationResultOfWorkflowProfile:
    if response.status_code == 200:
        response_200 = EnumerationResultOfWorkflowProfile.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: WorkflowProfileQuery | Unset = UNSET,
) -> EnumerationResultOfWorkflowProfile:
    """Enumerate workflow profiles

     Paginated workflow-profile enumeration with body or query filters.

    Args:
        body (WorkflowProfileQuery | Unset):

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
    body: WorkflowProfileQuery | Unset = UNSET,
) -> EnumerationResultOfWorkflowProfile:
    """Enumerate workflow profiles

     Paginated workflow-profile enumeration with body or query filters.

    Args:
        body (WorkflowProfileQuery | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )
