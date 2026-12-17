from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.prompt_template import PromptTemplate
from ...models.prompt_template_input import PromptTemplateInput


def _get_kwargs(
    name: str,
    *,
    body: PromptTemplateInput,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "put",
        "url": "/api/v1/prompt-templates/{name}".format(
            name=quote(str(name), safe=""),
        ),
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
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
    body: PromptTemplateInput,
) -> PromptTemplate:
    """Update a prompt template

     Updates the content and/or description of an existing prompt template by name. A new text writes a
    revision for each employee that names the template.

    Args:
        name (str): Template name (e.g. mission.rules)
        body (PromptTemplateInput):

    """

    return client.call(
        _get_kwargs(
            name=name,
            body=body,
        ),
        _parse_response,
    )


async def asyncio(
    name: str,
    *,
    client: ArmadaClient,
    body: PromptTemplateInput,
) -> PromptTemplate:
    """Update a prompt template

     Updates the content and/or description of an existing prompt template by name. A new text writes a
    revision for each employee that names the template.

    Args:
        name (str): Template name (e.g. mission.rules)
        body (PromptTemplateInput):

    """

    return await client.call_async(
        _get_kwargs(
            name=name,
            body=body,
        ),
        _parse_response,
    )
