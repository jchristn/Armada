from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.black_box_recovery_stats_request import BlackBoxRecoveryStatsRequest
from ...models.enumeration_result_of_black_box_recovery_stat import EnumerationResultOfBlackBoxRecoveryStat
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    body: BlackBoxRecoveryStatsRequest | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/blackbox/recovery-stats/enumerate",
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> EnumerationResultOfBlackBoxRecoveryStat:
    if response.status_code == 200:
        response_200 = EnumerationResultOfBlackBoxRecoveryStat.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: BlackBoxRecoveryStatsRequest | Unset = UNSET,
) -> EnumerationResultOfBlackBoxRecoveryStat:
    """Enumerate black box recovery statistics

     POST form of GET /api/v1/blackbox/recovery-stats: ruleId, vesselId and paging come from the body,
    and querystring values override them.

    Args:
        body (BlackBoxRecoveryStatsRequest | Unset):

    """

    return client.call(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )


async def asyncio(
    *,
    client: ArmadaClient,
    body: BlackBoxRecoveryStatsRequest | Unset = UNSET,
) -> EnumerationResultOfBlackBoxRecoveryStat:
    """Enumerate black box recovery statistics

     POST form of GET /api/v1/blackbox/recovery-stats: ruleId, vesselId and paging come from the body,
    and querystring values override them.

    Args:
        body (BlackBoxRecoveryStatsRequest | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )
