from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.black_box_storage_migration_job import BlackBoxStorageMigrationJob


def _get_kwargs(
    id: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/blackbox/storage/migrations/{id}".format(
            id=quote(str(id), safe=""),
        ),
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> BlackBoxStorageMigrationJob:
    if response.status_code == 200:
        response_200 = BlackBoxStorageMigrationJob.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
) -> BlackBoxStorageMigrationJob:
    """Get a black box storage migration job

     One storage migration job with its progress. Global admins only. 404 BlackBoxNotFound for an unknown
    job.

    Args:
        id (str): Migration job ID

    """

    return client.call(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )


async def asyncio(
    id: str,
    *,
    client: ArmadaClient,
) -> BlackBoxStorageMigrationJob:
    """Get a black box storage migration job

     One storage migration job with its progress. Global admins only. 404 BlackBoxNotFound for an unknown
    job.

    Args:
        id (str): Migration job ID

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )
