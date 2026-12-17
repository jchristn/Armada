from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.enumeration_result_of_runtime_login import EnumerationResultOfRuntimeLogin
from ...models.runtime_login_enumerate_request import RuntimeLoginEnumerateRequest
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    body: RuntimeLoginEnumerateRequest | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    params: dict[str, Any] = {}

    params["maxResults"] = max_results

    params["skip"] = skip

    params["continuationToken"] = continuation_token

    params = {k: v for k, v in params.items() if v is not UNSET and v is not None}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/runtime-logins/enumerate",
        "params": params,
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> EnumerationResultOfRuntimeLogin:
    if response.status_code == 200:
        response_200 = EnumerationResultOfRuntimeLogin.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: RuntimeLoginEnumerateRequest | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
) -> EnumerationResultOfRuntimeLogin:
    """Enumerate runtime logins

     Paginated, filtered enumeration of runtime logins. The body is the shared EnumerationQuery
    (MaxResults 1 to 1000 default 10, Skip, ContinuationToken, Order, CreatedAfter, CreatedBefore,
    Status) plus Runtime, HarborId, AdmiralHostOnly, Name, AccountEmail, Active, SortBy (CreatedUtc,
    Name, LastVerifiedUtc, LoginExpiresUtc or Usage) and IncludeUsage (adds each row's compact usage
    summary, Usage). Querystring values override the body.

    Args:
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        body (RuntimeLoginEnumerateRequest | Unset):

    """

    return client.call(
        _get_kwargs(
            body=body,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
        ),
        _parse_response,
    )


async def asyncio(
    *,
    client: ArmadaClient,
    body: RuntimeLoginEnumerateRequest | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
) -> EnumerationResultOfRuntimeLogin:
    """Enumerate runtime logins

     Paginated, filtered enumeration of runtime logins. The body is the shared EnumerationQuery
    (MaxResults 1 to 1000 default 10, Skip, ContinuationToken, Order, CreatedAfter, CreatedBefore,
    Status) plus Runtime, HarborId, AdmiralHostOnly, Name, AccountEmail, Active, SortBy (CreatedUtc,
    Name, LastVerifiedUtc, LoginExpiresUtc or Usage) and IncludeUsage (adds each row's compact usage
    summary, Usage). Querystring values override the body.

    Args:
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        body (RuntimeLoginEnumerateRequest | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
        ),
        _parse_response,
    )
