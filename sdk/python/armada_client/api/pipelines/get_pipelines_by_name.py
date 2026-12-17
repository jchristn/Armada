from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.pipeline import Pipeline


def _get_kwargs(
    name: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/pipelines/{name}".format(
            name=quote(str(name), safe=""),
        ),
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> Pipeline:
    if response.status_code == 200:
        response_200 = Pipeline.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    name: str,
    *,
    client: ArmadaClient,
) -> Pipeline:
    """Get a pipeline by name

     Returns a single pipeline by its unique name, including its stages.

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
) -> Pipeline:
    """Get a pipeline by name

     Returns a single pipeline by its unique name, including its stages.

    Args:
        name (str): Pipeline name (e.g. WorkerOnly, FullPipeline)

    """

    return await client.call_async(
        _get_kwargs(
            name=name,
        ),
        _parse_response,
    )
