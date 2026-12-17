from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.enumeration_result_of_handoff_artifact import EnumerationResultOfHandoffArtifact
from ...types import UNSET, Unset


def _get_kwargs(
    id: str,
    *,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
) -> dict[str, Any]:

    params: dict[str, Any] = {}

    params["maxResults"] = max_results

    params["skip"] = skip

    params["continuationToken"] = continuation_token

    params = {k: v for k, v in params.items() if v is not UNSET and v is not None}

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/missions/{id}/handoff-artifacts".format(
            id=quote(str(id), safe=""),
        ),
        "params": params,
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> EnumerationResultOfHandoffArtifact:
    if response.status_code == 200:
        response_200 = EnumerationResultOfHandoffArtifact.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
) -> EnumerationResultOfHandoffArtifact:
    """List a mission's handoff artifacts

     One page of the handoff artifacts of a mission (one per stage attempt), newest first. Output and
    diff text are left out (outputLength and diffLength stay); get one artifact for them. A global admin
    sees every tenant, everyone else their own tenant; a captain session sees its own voyage. 404 when
    the mission does not exist or is out of scope.

    Args:
        id (str): Mission ID (msn_ prefix)
        max_results (int | Unset): Most records to return, 1 to 1000 (default 25)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same

    """

    return client.call(
        _get_kwargs(
            id=id,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
        ),
        _parse_response,
    )


async def asyncio(
    id: str,
    *,
    client: ArmadaClient,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
) -> EnumerationResultOfHandoffArtifact:
    """List a mission's handoff artifacts

     One page of the handoff artifacts of a mission (one per stage attempt), newest first. Output and
    diff text are left out (outputLength and diffLength stay); get one artifact for them. A global admin
    sees every tenant, everyone else their own tenant; a captain session sees its own voyage. 404 when
    the mission does not exist or is out of scope.

    Args:
        id (str): Mission ID (msn_ prefix)
        max_results (int | Unset): Most records to return, 1 to 1000 (default 25)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
        ),
        _parse_response,
    )
