from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.enumeration_result_of_token_usage_record import EnumerationResultOfTokenUsageRecord
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    model: str | Unset = UNSET,
    runtime: str | Unset = UNSET,
    source: str | Unset = UNSET,
    source_id: str | Unset = UNSET,
    vessel_id: str | Unset = UNSET,
    captain_id: str | Unset = UNSET,
    harbor_id: str | Unset = UNSET,
    from_utc: str | Unset = UNSET,
    to_utc: str | Unset = UNSET,
) -> dict[str, Any]:

    params: dict[str, Any] = {}

    params["maxResults"] = max_results

    params["skip"] = skip

    params["continuationToken"] = continuation_token

    params["model"] = model

    params["runtime"] = runtime

    params["source"] = source

    params["sourceId"] = source_id

    params["vesselId"] = vessel_id

    params["captainId"] = captain_id

    params["harborId"] = harbor_id

    params["fromUtc"] = from_utc

    params["toUtc"] = to_utc

    params = {k: v for k, v in params.items() if v is not UNSET and v is not None}

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/token-usage",
        "params": params,
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> EnumerationResultOfTokenUsageRecord:
    if response.status_code == 200:
        response_200 = EnumerationResultOfTokenUsageRecord.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    model: str | Unset = UNSET,
    runtime: str | Unset = UNSET,
    source: str | Unset = UNSET,
    source_id: str | Unset = UNSET,
    vessel_id: str | Unset = UNSET,
    captain_id: str | Unset = UNSET,
    harbor_id: str | Unset = UNSET,
    from_utc: str | Unset = UNSET,
    to_utc: str | Unset = UNSET,
) -> EnumerationResultOfTokenUsageRecord:
    """List token-usage records

     Returns paginated token-usage records scoped to the authenticated caller.

    Args:
        max_results (int | Unset): Most records to return, 1 to 1000 (default 25)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        model (str | Unset): Optional model filter
        runtime (str | Unset): Optional runtime filter
        source (str | Unset): Optional source filter (mission, chat, planning, synthetic)
        source_id (str | Unset): Optional exact work or synthetic batch identifier
        vessel_id (str | Unset): Optional vessel filter
        captain_id (str | Unset): Optional captain filter
        harbor_id (str | Unset): Optional Harbor filter: usage of work that ran on this Harbor
        from_utc (str | Unset): Optional lower bound UTC timestamp
        to_utc (str | Unset): Optional upper bound UTC timestamp

    """

    return client.call(
        _get_kwargs(
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            model=model,
            runtime=runtime,
            source=source,
            source_id=source_id,
            vessel_id=vessel_id,
            captain_id=captain_id,
            harbor_id=harbor_id,
            from_utc=from_utc,
            to_utc=to_utc,
        ),
        _parse_response,
    )


async def asyncio(
    *,
    client: ArmadaClient,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    model: str | Unset = UNSET,
    runtime: str | Unset = UNSET,
    source: str | Unset = UNSET,
    source_id: str | Unset = UNSET,
    vessel_id: str | Unset = UNSET,
    captain_id: str | Unset = UNSET,
    harbor_id: str | Unset = UNSET,
    from_utc: str | Unset = UNSET,
    to_utc: str | Unset = UNSET,
) -> EnumerationResultOfTokenUsageRecord:
    """List token-usage records

     Returns paginated token-usage records scoped to the authenticated caller.

    Args:
        max_results (int | Unset): Most records to return, 1 to 1000 (default 25)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        model (str | Unset): Optional model filter
        runtime (str | Unset): Optional runtime filter
        source (str | Unset): Optional source filter (mission, chat, planning, synthetic)
        source_id (str | Unset): Optional exact work or synthetic batch identifier
        vessel_id (str | Unset): Optional vessel filter
        captain_id (str | Unset): Optional captain filter
        harbor_id (str | Unset): Optional Harbor filter: usage of work that ran on this Harbor
        from_utc (str | Unset): Optional lower bound UTC timestamp
        to_utc (str | Unset): Optional upper bound UTC timestamp

    """

    return await client.call_async(
        _get_kwargs(
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            model=model,
            runtime=runtime,
            source=source,
            source_id=source_id,
            vessel_id=vessel_id,
            captain_id=captain_id,
            harbor_id=harbor_id,
            from_utc=from_utc,
            to_utc=to_utc,
        ),
        _parse_response,
    )
