from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.server_reset_result import ServerResetResult


def _get_kwargs() -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/server/reset",
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> ServerResetResult:
    if response.status_code == 200:
        response_200 = ServerResetResult.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
) -> ServerResetResult:
    """Factory reset

     Resets the SQLite database to a new one (copied over the open database, never deleted under it) and
    deletes the docks, repos and logs directories, in that order. Preserves the settings file. Restart
    Armada afterwards to create the default administrator again. Refused with 400 (Data.Code
    FactoryResetSqliteOnly) on PostgreSQL, where nothing is deleted, and with 409
    (FactoryResetWorkRunning) while a captain is working. A step that fails answers 500
    (FactoryResetIncomplete) with what was already reset in Data.Deleted.

    """

    return client.call(_get_kwargs(), _parse_response)


async def asyncio(
    *,
    client: ArmadaClient,
) -> ServerResetResult:
    """Factory reset

     Resets the SQLite database to a new one (copied over the open database, never deleted under it) and
    deletes the docks, repos and logs directories, in that order. Preserves the settings file. Restart
    Armada afterwards to create the default administrator again. Refused with 400 (Data.Code
    FactoryResetSqliteOnly) on PostgreSQL, where nothing is deleted, and with 409
    (FactoryResetWorkRunning) while a captain is working. A step that fails answers 500
    (FactoryResetIncomplete) with what was already reset in Data.Deleted.

    """

    return await client.call_async(_get_kwargs(), _parse_response)
