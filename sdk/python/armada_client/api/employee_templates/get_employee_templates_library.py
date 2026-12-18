from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.enumeration_result_of_employee_template_library_entry import (
    EnumerationResultOfEmployeeTemplateLibraryEntry,
)
from ...types import UNSET, Unset


def _get_kwargs(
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
        "url": "/api/v1/employee-templates/library",
        "params": params,
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> EnumerationResultOfEmployeeTemplateLibraryEntry:
    if response.status_code == 200:
        response_200 = EnumerationResultOfEmployeeTemplateLibraryEntry.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
) -> EnumerationResultOfEmployeeTemplateLibraryEntry:
    """List the template library

     The role templates that ship with Armada, in the order a whole company is hired in (each after the
    role it reports to), with Added set on the ones the tenant has added. Paging by maxResults, skip and
    continuationToken in the query string.

    Args:
        max_results (int | Unset): Page size
        skip (int | Unset): Rows to skip
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same

    """

    return client.call(
        _get_kwargs(
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
        ),
        _parse_response,
    )


async def asyncio(
    *,
    client: ArmadaClient,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
) -> EnumerationResultOfEmployeeTemplateLibraryEntry:
    """List the template library

     The role templates that ship with Armada, in the order a whole company is hired in (each after the
    role it reports to), with Added set on the ones the tenant has added. Paging by maxResults, skip and
    continuationToken in the query string.

    Args:
        max_results (int | Unset): Page size
        skip (int | Unset): Rows to skip
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same

    """

    return await client.call_async(
        _get_kwargs(
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
        ),
        _parse_response,
    )
