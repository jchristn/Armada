from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.enumeration_result_of_runbook_execution import EnumerationResultOfRunbookExecution
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    runbook_id: str | Unset = UNSET,
    deployment_id: str | Unset = UNSET,
    incident_id: str | Unset = UNSET,
    status: str | Unset = UNSET,
    search: str | Unset = UNSET,
) -> dict[str, Any]:

    params: dict[str, Any] = {}

    params["maxResults"] = max_results

    params["skip"] = skip

    params["continuationToken"] = continuation_token

    params["runbookId"] = runbook_id

    params["deploymentId"] = deployment_id

    params["incidentId"] = incident_id

    params["status"] = status

    params["search"] = search

    params = {k: v for k, v in params.items() if v is not UNSET and v is not None}

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/runbook-executions",
        "params": params,
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> EnumerationResultOfRunbookExecution:
    if response.status_code == 200:
        response_200 = EnumerationResultOfRunbookExecution.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    runbook_id: str | Unset = UNSET,
    deployment_id: str | Unset = UNSET,
    incident_id: str | Unset = UNSET,
    status: str | Unset = UNSET,
    search: str | Unset = UNSET,
) -> EnumerationResultOfRunbookExecution:
    """List runbook executions

     Returns paginated event-backed runbook execution records.

    Args:
        max_results (int | Unset): Most records to return, 1 to 1000 (default 50)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        runbook_id (str | Unset): Optional runbook filter
        deployment_id (str | Unset): Optional deployment filter
        incident_id (str | Unset): Optional incident filter
        status (str | Unset): Optional status filter
        search (str | Unset): Optional free-text search

    """

    return client.call(
        _get_kwargs(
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
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    runbook_id: str | Unset = UNSET,
    deployment_id: str | Unset = UNSET,
    incident_id: str | Unset = UNSET,
    status: str | Unset = UNSET,
    search: str | Unset = UNSET,
) -> EnumerationResultOfRunbookExecution:
    """List runbook executions

     Returns paginated event-backed runbook execution records.

    Args:
        max_results (int | Unset): Most records to return, 1 to 1000 (default 50)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        runbook_id (str | Unset): Optional runbook filter
        deployment_id (str | Unset): Optional deployment filter
        incident_id (str | Unset): Optional incident filter
        status (str | Unset): Optional status filter
        search (str | Unset): Optional free-text search

    """

    return await client.call_async(
        _get_kwargs(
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
