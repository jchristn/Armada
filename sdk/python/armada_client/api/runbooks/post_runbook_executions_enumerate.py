from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.enumeration_result_of_runbook_execution import EnumerationResultOfRunbookExecution
from ...models.post_runbook_executions_enumerate_status import PostRunbookExecutionsEnumerateStatus
from ...models.runbook_execution_query import RunbookExecutionQuery
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    body: RunbookExecutionQuery | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    runbook_id: str | Unset = UNSET,
    deployment_id: str | Unset = UNSET,
    incident_id: str | Unset = UNSET,
    status: PostRunbookExecutionsEnumerateStatus | Unset = UNSET,
    search: str | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    params: dict[str, Any] = {}

    params["maxResults"] = max_results

    params["skip"] = skip

    params["continuationToken"] = continuation_token

    params["runbookId"] = runbook_id

    params["deploymentId"] = deployment_id

    params["incidentId"] = incident_id

    json_status: str | Unset = UNSET
    if not isinstance(status, Unset):
        json_status = status.value

    params["status"] = json_status

    params["search"] = search

    params = {k: v for k, v in params.items() if v is not UNSET and v is not None}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/runbook-executions/enumerate",
        "params": params,
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> EnumerationResultOfRunbookExecution:
    if response.status_code == 200:
        response_200 = EnumerationResultOfRunbookExecution.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: RunbookExecutionQuery | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    runbook_id: str | Unset = UNSET,
    deployment_id: str | Unset = UNSET,
    incident_id: str | Unset = UNSET,
    status: PostRunbookExecutionsEnumerateStatus | Unset = UNSET,
    search: str | Unset = UNSET,
) -> EnumerationResultOfRunbookExecution:
    """Enumerate runbook executions

     Paginated runbook-execution enumeration using a JSON body and optional querystring overrides.

    Args:
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        runbook_id (str | Unset): Filter: runbookId
        deployment_id (str | Unset): Filter: deploymentId
        incident_id (str | Unset): Filter: incidentId
        status (PostRunbookExecutionsEnumerateStatus | Unset): Filter: status
        search (str | Unset): Filter: search
        body (RunbookExecutionQuery | Unset):

    """

    return client.call(
        _get_kwargs(
            body=body,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            runbook_id=runbook_id,
            deployment_id=deployment_id,
            incident_id=incident_id,
            status=status,
            search=search,
        ),
        _parse_response,
    )


async def asyncio(
    *,
    client: ArmadaClient,
    body: RunbookExecutionQuery | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    runbook_id: str | Unset = UNSET,
    deployment_id: str | Unset = UNSET,
    incident_id: str | Unset = UNSET,
    status: PostRunbookExecutionsEnumerateStatus | Unset = UNSET,
    search: str | Unset = UNSET,
) -> EnumerationResultOfRunbookExecution:
    """Enumerate runbook executions

     Paginated runbook-execution enumeration using a JSON body and optional querystring overrides.

    Args:
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        runbook_id (str | Unset): Filter: runbookId
        deployment_id (str | Unset): Filter: deploymentId
        incident_id (str | Unset): Filter: incidentId
        status (PostRunbookExecutionsEnumerateStatus | Unset): Filter: status
        search (str | Unset): Filter: search
        body (RunbookExecutionQuery | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            runbook_id=runbook_id,
            deployment_id=deployment_id,
            incident_id=incident_id,
            status=status,
            search=search,
        ),
        _parse_response,
    )
