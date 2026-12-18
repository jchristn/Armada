from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.enumeration_result_of_runbook import EnumerationResultOfRunbook
from ...models.post_runbooks_enumerate_default_check_type import PostRunbooksEnumerateDefaultCheckType
from ...models.runbook_query import RunbookQuery
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    body: RunbookQuery | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    workflow_profile_id: str | Unset = UNSET,
    environment_id: str | Unset = UNSET,
    default_check_type: PostRunbooksEnumerateDefaultCheckType | Unset = UNSET,
    active: bool | Unset = UNSET,
    search: str | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    params: dict[str, Any] = {}

    params["maxResults"] = max_results

    params["skip"] = skip

    params["continuationToken"] = continuation_token

    params["workflowProfileId"] = workflow_profile_id

    params["environmentId"] = environment_id

    json_default_check_type: str | Unset = UNSET
    if not isinstance(default_check_type, Unset):
        json_default_check_type = default_check_type.value

    params["defaultCheckType"] = json_default_check_type

    params["active"] = active

    params["search"] = search

    params = {k: v for k, v in params.items() if v is not UNSET and v is not None}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/runbooks/enumerate",
        "params": params,
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> EnumerationResultOfRunbook:
    if response.status_code == 200:
        response_200 = EnumerationResultOfRunbook.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: RunbookQuery | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    workflow_profile_id: str | Unset = UNSET,
    environment_id: str | Unset = UNSET,
    default_check_type: PostRunbooksEnumerateDefaultCheckType | Unset = UNSET,
    active: bool | Unset = UNSET,
    search: str | Unset = UNSET,
) -> EnumerationResultOfRunbook:
    """Enumerate runbooks

     Paginated runbook enumeration using a JSON body and optional querystring overrides.

    Args:
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        workflow_profile_id (str | Unset): Filter: workflowProfileId
        environment_id (str | Unset): Filter: environmentId
        default_check_type (PostRunbooksEnumerateDefaultCheckType | Unset): Filter:
            defaultCheckType
        active (bool | Unset): Filter: active
        search (str | Unset): Filter: search
        body (RunbookQuery | Unset):

    """

    return client.call(
        _get_kwargs(
            body=body,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            workflow_profile_id=workflow_profile_id,
            environment_id=environment_id,
            default_check_type=default_check_type,
            active=active,
            search=search,
        ),
        _parse_response,
    )


async def asyncio(
    *,
    client: ArmadaClient,
    body: RunbookQuery | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    workflow_profile_id: str | Unset = UNSET,
    environment_id: str | Unset = UNSET,
    default_check_type: PostRunbooksEnumerateDefaultCheckType | Unset = UNSET,
    active: bool | Unset = UNSET,
    search: str | Unset = UNSET,
) -> EnumerationResultOfRunbook:
    """Enumerate runbooks

     Paginated runbook enumeration using a JSON body and optional querystring overrides.

    Args:
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        workflow_profile_id (str | Unset): Filter: workflowProfileId
        environment_id (str | Unset): Filter: environmentId
        default_check_type (PostRunbooksEnumerateDefaultCheckType | Unset): Filter:
            defaultCheckType
        active (bool | Unset): Filter: active
        search (str | Unset): Filter: search
        body (RunbookQuery | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            workflow_profile_id=workflow_profile_id,
            environment_id=environment_id,
            default_check_type=default_check_type,
            active=active,
            search=search,
        ),
        _parse_response,
    )
