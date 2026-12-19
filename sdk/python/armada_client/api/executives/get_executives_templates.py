from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.executive_template_list import ExecutiveTemplateList


def _get_kwargs() -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/executives/templates",
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> ExecutiveTemplateList:
    if response.status_code == 200:
        response_200 = ExecutiveTemplateList.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
) -> ExecutiveTemplateList:
    """List executive templates

     What an executive can be started from: a title, a description, instructions and a draft standing
    order, so that it also works when nobody talks to it. A template carries no authority. Send its Id
    as Template when you create an executive, or leave Template out to start blank.

    """

    return client.call(_get_kwargs(), _parse_response)


async def asyncio(
    *,
    client: ArmadaClient,
) -> ExecutiveTemplateList:
    """List executive templates

     What an executive can be started from: a title, a description, instructions and a draft standing
    order, so that it also works when nobody talks to it. A template carries no authority. Send its Id
    as Template when you create an executive, or leave Template out to start blank.

    """

    return await client.call_async(_get_kwargs(), _parse_response)
