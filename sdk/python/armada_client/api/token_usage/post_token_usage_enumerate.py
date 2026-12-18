import datetime
from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.enumeration_result_of_token_usage_record import EnumerationResultOfTokenUsageRecord
from ...models.token_usage_query import TokenUsageQuery
from ...types import UNSET, Unset
from ...wire import utc_text


def _get_kwargs(
    *,
    body: TokenUsageQuery | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    tenant_id: str | Unset = UNSET,
    user_id: str | Unset = UNSET,
    model: str | Unset = UNSET,
    runtime: str | Unset = UNSET,
    source: str | Unset = UNSET,
    source_id: str | Unset = UNSET,
    vessel_id: str | Unset = UNSET,
    captain_id: str | Unset = UNSET,
    harbor_id: str | Unset = UNSET,
    from_utc: datetime.datetime | Unset = UNSET,
    to_utc: datetime.datetime | Unset = UNSET,
    bucket_minutes: float | Unset = UNSET,
    model_limit: int | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    params: dict[str, Any] = {}

    params["maxResults"] = max_results

    params["skip"] = skip

    params["continuationToken"] = continuation_token

    params["tenantId"] = tenant_id

    params["userId"] = user_id

    params["model"] = model

    params["runtime"] = runtime

    params["source"] = source

    params["sourceId"] = source_id

    params["vesselId"] = vessel_id

    params["captainId"] = captain_id

    params["harborId"] = harbor_id

    json_from_utc: str | Unset = UNSET
    if not isinstance(from_utc, Unset):
        json_from_utc = utc_text(from_utc)
    params["fromUtc"] = json_from_utc

    json_to_utc: str | Unset = UNSET
    if not isinstance(to_utc, Unset):
        json_to_utc = utc_text(to_utc)
    params["toUtc"] = json_to_utc

    params["bucketMinutes"] = bucket_minutes

    params["modelLimit"] = model_limit

    params = {k: v for k, v in params.items() if v is not UNSET and v is not None}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/token-usage/enumerate",
        "params": params,
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> EnumerationResultOfTokenUsageRecord:
    if response.status_code == 200:
        response_200 = EnumerationResultOfTokenUsageRecord.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: TokenUsageQuery | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    tenant_id: str | Unset = UNSET,
    user_id: str | Unset = UNSET,
    model: str | Unset = UNSET,
    runtime: str | Unset = UNSET,
    source: str | Unset = UNSET,
    source_id: str | Unset = UNSET,
    vessel_id: str | Unset = UNSET,
    captain_id: str | Unset = UNSET,
    harbor_id: str | Unset = UNSET,
    from_utc: datetime.datetime | Unset = UNSET,
    to_utc: datetime.datetime | Unset = UNSET,
    bucket_minutes: float | Unset = UNSET,
    model_limit: int | Unset = UNSET,
) -> EnumerationResultOfTokenUsageRecord:
    """Enumerate token-usage records

     One page of token-usage records scoped to the authenticated caller. The JSON body (TokenUsageQuery)
    carries the filters, MaxResults (1 to 1000, default 25), Skip and ContinuationToken; querystring
    values override it.

    Args:
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        tenant_id (str | Unset): Tenant filter for a global administrator
        user_id (str | Unset): Owner filter for an administrator
        model (str | Unset): Filter: model
        runtime (str | Unset): Filter: runtime
        source (str | Unset): Filter: source
        source_id (str | Unset): Filter: sourceId
        vessel_id (str | Unset): Filter: vesselId
        captain_id (str | Unset): Filter: captainId
        harbor_id (str | Unset): Filter: harborId
        from_utc (datetime.datetime | Unset): Filter: fromUtc
        to_utc (datetime.datetime | Unset): Filter: toUtc
        bucket_minutes (float | Unset): Filter: bucketMinutes
        model_limit (int | Unset): Filter: modelLimit
        body (TokenUsageQuery | Unset):

    """

    return client.call(
        _get_kwargs(
            body=body,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            tenant_id=tenant_id,
            user_id=user_id,
            model=model,
            runtime=runtime,
            source=source,
            source_id=source_id,
            vessel_id=vessel_id,
            captain_id=captain_id,
            harbor_id=harbor_id,
            from_utc=from_utc,
            to_utc=to_utc,
            bucket_minutes=bucket_minutes,
            model_limit=model_limit,
        ),
        _parse_response,
    )


async def asyncio(
    *,
    client: ArmadaClient,
    body: TokenUsageQuery | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    tenant_id: str | Unset = UNSET,
    user_id: str | Unset = UNSET,
    model: str | Unset = UNSET,
    runtime: str | Unset = UNSET,
    source: str | Unset = UNSET,
    source_id: str | Unset = UNSET,
    vessel_id: str | Unset = UNSET,
    captain_id: str | Unset = UNSET,
    harbor_id: str | Unset = UNSET,
    from_utc: datetime.datetime | Unset = UNSET,
    to_utc: datetime.datetime | Unset = UNSET,
    bucket_minutes: float | Unset = UNSET,
    model_limit: int | Unset = UNSET,
) -> EnumerationResultOfTokenUsageRecord:
    """Enumerate token-usage records

     One page of token-usage records scoped to the authenticated caller. The JSON body (TokenUsageQuery)
    carries the filters, MaxResults (1 to 1000, default 25), Skip and ContinuationToken; querystring
    values override it.

    Args:
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        tenant_id (str | Unset): Tenant filter for a global administrator
        user_id (str | Unset): Owner filter for an administrator
        model (str | Unset): Filter: model
        runtime (str | Unset): Filter: runtime
        source (str | Unset): Filter: source
        source_id (str | Unset): Filter: sourceId
        vessel_id (str | Unset): Filter: vesselId
        captain_id (str | Unset): Filter: captainId
        harbor_id (str | Unset): Filter: harborId
        from_utc (datetime.datetime | Unset): Filter: fromUtc
        to_utc (datetime.datetime | Unset): Filter: toUtc
        bucket_minutes (float | Unset): Filter: bucketMinutes
        model_limit (int | Unset): Filter: modelLimit
        body (TokenUsageQuery | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            tenant_id=tenant_id,
            user_id=user_id,
            model=model,
            runtime=runtime,
            source=source,
            source_id=source_id,
            vessel_id=vessel_id,
            captain_id=captain_id,
            harbor_id=harbor_id,
            from_utc=from_utc,
            to_utc=to_utc,
            bucket_minutes=bucket_minutes,
            model_limit=model_limit,
        ),
        _parse_response,
    )
