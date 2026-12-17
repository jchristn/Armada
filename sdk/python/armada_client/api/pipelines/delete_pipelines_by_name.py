from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError


def _get_kwargs(
    name: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "delete",
        "url": "/api/v1/pipelines/{name}".format(
            name=quote(str(name), safe=""),
        ),
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> None:
    if response.status_code == 204:
        return None

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    name: str,
    *,
    client: ArmadaClient,
) -> None:
    """Delete a pipeline

     Deletes a pipeline by name. Built-in pipelines cannot be deleted.

    Args:
        name (str): Pipeline name (e.g. WorkerOnly, FullPipeline)

    """

    return client.call(
        _get_kwargs(
            name=name,
        ),
        _parse_response,
    )


async def asyncio(
    name: str,
    *,
    client: ArmadaClient,
) -> None:
    """Delete a pipeline

     Deletes a pipeline by name. Built-in pipelines cannot be deleted.

    Args:
        name (str): Pipeline name (e.g. WorkerOnly, FullPipeline)

    """

    return await client.call_async(
        _get_kwargs(
            name=name,
        ),
        _parse_response,
    )
