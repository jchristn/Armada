from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.enumeration_query import EnumerationQuery
from ...models.enumeration_result_of_harbor_job_record import EnumerationResultOfHarborJobRecord
from ...types import UNSET, Unset


def _get_kwargs(
    id: str,
    *,
    body: EnumerationQuery | Unset = UNSET,
    open_: bool | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    params: dict[str, Any] = {}

    params["open"] = open_

    params = {k: v for k, v in params.items() if v is not UNSET and v is not None}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/harbors/{id}/jobs/enumerate".format(
            id=quote(str(id), safe=""),
        ),
        "params": params,
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> EnumerationResultOfHarborJobRecord:
    if response.status_code == 200:
        response_200 = EnumerationResultOfHarborJobRecord.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    body: EnumerationQuery | Unset = UNSET,
    open_: bool | Unset = UNSET,
) -> EnumerationResultOfHarborJobRecord:
    """[Experimental] Enumerate a Harbor's jobs

     One page of the captain launches the Admiral recorded on a Harbor, newest first. The JSON body
    (EnumerationQuery) carries MaxResults (1 to 1000, default 10), Skip, ContinuationToken,
    CreatedAfter, and CreatedBefore (default: the last 7 days); open=true in the querystring lists only
    jobs that have not ended.

    Args:
        id (str): Harbor ID (hbr_ prefix)
        open_ (bool | Unset): true to list only jobs that have not ended
        body (EnumerationQuery | Unset):

    """

    return client.call(
        _get_kwargs(
            id=id,
            body=body,
            open_=open_,
        ),
        _parse_response,
    )


async def asyncio(
    id: str,
    *,
    client: ArmadaClient,
    body: EnumerationQuery | Unset = UNSET,
    open_: bool | Unset = UNSET,
) -> EnumerationResultOfHarborJobRecord:
    """[Experimental] Enumerate a Harbor's jobs

     One page of the captain launches the Admiral recorded on a Harbor, newest first. The JSON body
    (EnumerationQuery) carries MaxResults (1 to 1000, default 10), Skip, ContinuationToken,
    CreatedAfter, and CreatedBefore (default: the last 7 days); open=true in the querystring lists only
    jobs that have not ended.

    Args:
        id (str): Harbor ID (hbr_ prefix)
        open_ (bool | Unset): true to list only jobs that have not ended
        body (EnumerationQuery | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
            open_=open_,
        ),
        _parse_response,
    )
