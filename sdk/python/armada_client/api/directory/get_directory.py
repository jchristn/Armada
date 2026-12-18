from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.enumeration_result_of_directory_entry import EnumerationResultOfDirectoryEntry
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    duty: str | Unset = UNSET,
    skill: str | Unset = UNSET,
    tag: str | Unset = UNSET,
    text: str | Unset = UNSET,
    from_: str | Unset = UNSET,
) -> dict[str, Any]:

    params: dict[str, Any] = {}

    params["maxResults"] = max_results

    params["skip"] = skip

    params["continuationToken"] = continuation_token

    params["duty"] = duty

    params["skill"] = skill

    params["tag"] = tag

    params["text"] = text

    params["from"] = from_

    params = {k: v for k, v in params.items() if v is not UNSET and v is not None}

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/directory",
        "params": params,
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> EnumerationResultOfDirectoryEntry:
    if response.status_code == 200:
        response_200 = EnumerationResultOfDirectoryEntry.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    duty: str | Unset = UNSET,
    skill: str | Unset = UNSET,
    tag: str | Unset = UNSET,
    text: str | Unset = UNSET,
    from_: str | Unset = UNSET,
) -> EnumerationResultOfDirectoryEntry:
    """Search the directory

     Finds employees by duty, skill (ID or name), tag (a duty or a skill category, lowercase) and text
    (every word in the name, handle, title or description), across the whole organization. Each match
    says how to reach it: Self, Direct (manager, report, team connection or shared employee),
    ThroughManager (via the common manager) or Unreachable (another organization). An employee's run
    searches from itself and does not see unreachable employees; a person sees every employee they may,
    and the reach from one when From names it. Managers, reports, connected and shared employees come in
    full, with their description.

    Args:
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        duty (str | Unset): A duty, such as Build or Judge
        skill (str | Unset): A skill ID or name
        tag (str | Unset): A tag: a duty or a skill category
        text (str | Unset): Words to find in the name, handle, title or description
        from_ (str | Unset): For a person: the employee to measure reach from (emp_ prefix)

    """

    return client.call(
        _get_kwargs(
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            duty=duty,
            skill=skill,
            tag=tag,
            text=text,
            from_=from_,
        ),
        _parse_response,
    )


async def asyncio(
    *,
    client: ArmadaClient,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    duty: str | Unset = UNSET,
    skill: str | Unset = UNSET,
    tag: str | Unset = UNSET,
    text: str | Unset = UNSET,
    from_: str | Unset = UNSET,
) -> EnumerationResultOfDirectoryEntry:
    """Search the directory

     Finds employees by duty, skill (ID or name), tag (a duty or a skill category, lowercase) and text
    (every word in the name, handle, title or description), across the whole organization. Each match
    says how to reach it: Self, Direct (manager, report, team connection or shared employee),
    ThroughManager (via the common manager) or Unreachable (another organization). An employee's run
    searches from itself and does not see unreachable employees; a person sees every employee they may,
    and the reach from one when From names it. Managers, reports, connected and shared employees come in
    full, with their description.

    Args:
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        duty (str | Unset): A duty, such as Build or Judge
        skill (str | Unset): A skill ID or name
        tag (str | Unset): A tag: a duty or a skill category
        text (str | Unset): Words to find in the name, handle, title or description
        from_ (str | Unset): For a person: the employee to measure reach from (emp_ prefix)

    """

    return await client.call_async(
        _get_kwargs(
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            duty=duty,
            skill=skill,
            tag=tag,
            text=text,
            from_=from_,
        ),
        _parse_response,
    )
