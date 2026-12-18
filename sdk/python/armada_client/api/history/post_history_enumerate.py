import datetime
from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.enumeration_result_of_historical_timeline_entry import EnumerationResultOfHistoricalTimelineEntry
from ...models.historical_timeline_query import HistoricalTimelineQuery
from ...models.post_history_enumerate_order import PostHistoryEnumerateOrder
from ...types import UNSET, Unset
from ...wire import utc_text


def _get_kwargs(
    *,
    body: HistoricalTimelineQuery | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    objective_id: str | Unset = UNSET,
    environment_id: str | Unset = UNSET,
    deployment_id: str | Unset = UNSET,
    incident_id: str | Unset = UNSET,
    postmortem_only: bool | Unset = UNSET,
    exclude_read_requests: bool | Unset = UNSET,
    actor: str | Unset = UNSET,
    text: str | Unset = UNSET,
    from_utc: datetime.datetime | Unset = UNSET,
    to_utc: datetime.datetime | Unset = UNSET,
    source_type: str | Unset = UNSET,
    vessel_id: str | Unset = UNSET,
    mission_id: str | Unset = UNSET,
    voyage_id: str | Unset = UNSET,
    order: PostHistoryEnumerateOrder | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    params: dict[str, Any] = {}

    params["maxResults"] = max_results

    params["skip"] = skip

    params["continuationToken"] = continuation_token

    params["objectiveId"] = objective_id

    params["environmentId"] = environment_id

    params["deploymentId"] = deployment_id

    params["incidentId"] = incident_id

    params["postmortemOnly"] = postmortem_only

    params["excludeReadRequests"] = exclude_read_requests

    params["actor"] = actor

    params["text"] = text

    json_from_utc: str | Unset = UNSET
    if not isinstance(from_utc, Unset):
        json_from_utc = utc_text(from_utc)
    params["fromUtc"] = json_from_utc

    json_to_utc: str | Unset = UNSET
    if not isinstance(to_utc, Unset):
        json_to_utc = utc_text(to_utc)
    params["toUtc"] = json_to_utc

    params["sourceType"] = source_type

    params["vesselId"] = vessel_id

    params["missionId"] = mission_id

    params["voyageId"] = voyage_id

    json_order: str | Unset = UNSET
    if not isinstance(order, Unset):
        json_order = order.value

    params["order"] = json_order

    params = {k: v for k, v in params.items() if v is not UNSET and v is not None}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/history/enumerate",
        "params": params,
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> EnumerationResultOfHistoricalTimelineEntry:
    if response.status_code == 200:
        response_200 = EnumerationResultOfHistoricalTimelineEntry.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: HistoricalTimelineQuery | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    objective_id: str | Unset = UNSET,
    environment_id: str | Unset = UNSET,
    deployment_id: str | Unset = UNSET,
    incident_id: str | Unset = UNSET,
    postmortem_only: bool | Unset = UNSET,
    exclude_read_requests: bool | Unset = UNSET,
    actor: str | Unset = UNSET,
    text: str | Unset = UNSET,
    from_utc: datetime.datetime | Unset = UNSET,
    to_utc: datetime.datetime | Unset = UNSET,
    source_type: str | Unset = UNSET,
    vessel_id: str | Unset = UNSET,
    mission_id: str | Unset = UNSET,
    voyage_id: str | Unset = UNSET,
    order: PostHistoryEnumerateOrder | Unset = UNSET,
) -> EnumerationResultOfHistoricalTimelineEntry:
    """Enumerate historical timeline entries

     One page of the unified cross-entity timeline using a JSON body (HistoricalTimelineQuery: the
    standard EnumerationQuery paging and Order plus the timeline filters) and optional querystring
    overrides. MaxResults is 1 to 1000 (default 50); TotalRecords counts every matching entry; ordering
    is by occurrence time with a stable tie-break, so consecutive pages never overlap.

    Args:
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        objective_id (str | Unset): Filter: objectiveId
        environment_id (str | Unset): Filter: environmentId
        deployment_id (str | Unset): Filter: deploymentId
        incident_id (str | Unset): Filter: incidentId
        postmortem_only (bool | Unset): Filter: postmortemOnly
        exclude_read_requests (bool | Unset): Filter: excludeReadRequests
        actor (str | Unset): Filter: actor
        text (str | Unset): Filter: text
        from_utc (datetime.datetime | Unset): Filter: fromUtc
        to_utc (datetime.datetime | Unset): Filter: toUtc
        source_type (str | Unset): Another name for sourceTypes
        vessel_id (str | Unset): Filter: vesselId
        mission_id (str | Unset): Filter: missionId
        voyage_id (str | Unset): Filter: voyageId
        order (PostHistoryEnumerateOrder | Unset): CreatedDescending (default) or CreatedAscending
        body (HistoricalTimelineQuery | Unset):

    """

    return client.call(
        _get_kwargs(
            body=body,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            objective_id=objective_id,
            environment_id=environment_id,
            deployment_id=deployment_id,
            incident_id=incident_id,
            postmortem_only=postmortem_only,
            exclude_read_requests=exclude_read_requests,
            actor=actor,
            text=text,
            from_utc=from_utc,
            to_utc=to_utc,
            source_type=source_type,
            vessel_id=vessel_id,
            mission_id=mission_id,
            voyage_id=voyage_id,
            order=order,
        ),
        _parse_response,
    )


async def asyncio(
    *,
    client: ArmadaClient,
    body: HistoricalTimelineQuery | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    objective_id: str | Unset = UNSET,
    environment_id: str | Unset = UNSET,
    deployment_id: str | Unset = UNSET,
    incident_id: str | Unset = UNSET,
    postmortem_only: bool | Unset = UNSET,
    exclude_read_requests: bool | Unset = UNSET,
    actor: str | Unset = UNSET,
    text: str | Unset = UNSET,
    from_utc: datetime.datetime | Unset = UNSET,
    to_utc: datetime.datetime | Unset = UNSET,
    source_type: str | Unset = UNSET,
    vessel_id: str | Unset = UNSET,
    mission_id: str | Unset = UNSET,
    voyage_id: str | Unset = UNSET,
    order: PostHistoryEnumerateOrder | Unset = UNSET,
) -> EnumerationResultOfHistoricalTimelineEntry:
    """Enumerate historical timeline entries

     One page of the unified cross-entity timeline using a JSON body (HistoricalTimelineQuery: the
    standard EnumerationQuery paging and Order plus the timeline filters) and optional querystring
    overrides. MaxResults is 1 to 1000 (default 50); TotalRecords counts every matching entry; ordering
    is by occurrence time with a stable tie-break, so consecutive pages never overlap.

    Args:
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        objective_id (str | Unset): Filter: objectiveId
        environment_id (str | Unset): Filter: environmentId
        deployment_id (str | Unset): Filter: deploymentId
        incident_id (str | Unset): Filter: incidentId
        postmortem_only (bool | Unset): Filter: postmortemOnly
        exclude_read_requests (bool | Unset): Filter: excludeReadRequests
        actor (str | Unset): Filter: actor
        text (str | Unset): Filter: text
        from_utc (datetime.datetime | Unset): Filter: fromUtc
        to_utc (datetime.datetime | Unset): Filter: toUtc
        source_type (str | Unset): Another name for sourceTypes
        vessel_id (str | Unset): Filter: vesselId
        mission_id (str | Unset): Filter: missionId
        voyage_id (str | Unset): Filter: voyageId
        order (PostHistoryEnumerateOrder | Unset): CreatedDescending (default) or CreatedAscending
        body (HistoricalTimelineQuery | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            objective_id=objective_id,
            environment_id=environment_id,
            deployment_id=deployment_id,
            incident_id=incident_id,
            postmortem_only=postmortem_only,
            exclude_read_requests=exclude_read_requests,
            actor=actor,
            text=text,
            from_utc=from_utc,
            to_utc=to_utc,
            source_type=source_type,
            vessel_id=vessel_id,
            mission_id=mission_id,
            voyage_id=voyage_id,
            order=order,
        ),
        _parse_response,
    )
