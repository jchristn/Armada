from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.ask_work_snapshot import AskWorkSnapshot


def _get_kwargs(
    id: str,
    work_id: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/ask/threads/{id}/work/{work_id}".format(
            id=quote(str(id), safe=""),
            work_id=quote(str(work_id), safe=""),
        ),
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> AskWorkSnapshot:
    if response.status_code == 200:
        response_200 = AskWorkSnapshot.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    work_id: str,
    *,
    client: ArmadaClient,
) -> AskWorkSnapshot:
    """Read a work snapshot

     Builds the current snapshot (work card data: status and counts, with MissionCount and TargetCount)
    of one tracked item of the thread. Its rows are paged with POST .../work/{workId}/missions/enumerate
    and .../targets/enumerate.

    Args:
        id (str): Thread ID (ath_ prefix)
        work_id (str): Tracked work ID (atw_ prefix)

    """

    return client.call(
        _get_kwargs(
            id=id,
            work_id=work_id,
        ),
        _parse_response,
    )


async def asyncio(
    id: str,
    work_id: str,
    *,
    client: ArmadaClient,
) -> AskWorkSnapshot:
    """Read a work snapshot

     Builds the current snapshot (work card data: status and counts, with MissionCount and TargetCount)
    of one tracked item of the thread. Its rows are paged with POST .../work/{workId}/missions/enumerate
    and .../targets/enumerate.

    Args:
        id (str): Thread ID (ath_ prefix)
        work_id (str): Tracked work ID (atw_ prefix)

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            work_id=work_id,
        ),
        _parse_response,
    )
