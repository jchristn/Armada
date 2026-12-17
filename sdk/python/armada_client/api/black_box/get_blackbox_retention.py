from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.black_box_retention_status import BlackBoxRetentionStatus


def _get_kwargs() -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/blackbox/retention",
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> BlackBoxRetentionStatus:
    if response.status_code == 200:
        response_200 = BlackBoxRetentionStatus.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
) -> BlackBoxRetentionStatus:
    """Get black box retention status

     The retention policy, entry counts (total, pinned, deleting, expired), bytes, the next garbage
    collection run and the last run's report. A tenant admin sees its own tenant's counts; a global
    admin sees every tenant.

    """

    return client.call(_get_kwargs(), _parse_response)


async def asyncio(
    *,
    client: ArmadaClient,
) -> BlackBoxRetentionStatus:
    """Get black box retention status

     The retention policy, entry counts (total, pinned, deleting, expired), bytes, the next garbage
    collection run and the last run's report. A tenant admin sees its own tenant's counts; a global
    admin sees every tenant.

    """

    return await client.call_async(_get_kwargs(), _parse_response)
