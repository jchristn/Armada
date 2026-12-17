from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.backup_restore_result import BackupRestoreResult
from ...types import File


def _get_kwargs(
    *,
    body: File,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/restore",
    }

    _kwargs["content"] = body.payload

    headers["Content-Type"] = "application/zip"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> BackupRestoreResult:
    if response.status_code == 200:
        response_200 = BackupRestoreResult.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: File,
) -> BackupRestoreResult:
    """Restore from backup

     Accepts a ZIP backup file in the request body and restores the database and settings. Server restart
    recommended after restore.

    Args:
        body (File):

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
    body: File,
) -> BackupRestoreResult:
    """Restore from backup

     Accepts a ZIP backup file in the request body and restores the database and settings. Server restart
    recommended after restore.

    Args:
        body (File):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )
