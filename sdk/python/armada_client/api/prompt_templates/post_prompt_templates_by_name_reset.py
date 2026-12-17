from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.prompt_template import PromptTemplate


def _get_kwargs(
    name: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/prompt-templates/{name}/reset".format(
            name=quote(str(name), safe=""),
        ),
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> PromptTemplate:
    if response.status_code == 200:
        response_200 = PromptTemplate.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    name: str,
    *,
    client: ArmadaClient,
) -> PromptTemplate:
    """Reset a prompt template to default

     Resets a prompt template to its embedded resource default content.

    Args:
        name (str): Template name (e.g. mission.rules)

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
) -> PromptTemplate:
    """Reset a prompt template to default

     Resets a prompt template to its embedded resource default content.

    Args:
        name (str): Template name (e.g. mission.rules)

    """

    return await client.call_async(
        _get_kwargs(
            name=name,
        ),
        _parse_response,
    )
