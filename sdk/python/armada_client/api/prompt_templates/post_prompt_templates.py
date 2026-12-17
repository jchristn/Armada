from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.prompt_template import PromptTemplate
from ...models.prompt_template_input import PromptTemplateInput


def _get_kwargs(
    *,
    body: PromptTemplateInput,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/prompt-templates",
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> PromptTemplate:
    if response.status_code == 201:
        response_201 = PromptTemplate.from_dict(response.json())

        return response_201

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: PromptTemplateInput,
) -> PromptTemplate:
    """Create a prompt template

     Creates a new prompt template with a unique name, category, and prompt content.

    Args:
        body (PromptTemplateInput):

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
    body: PromptTemplateInput,
) -> PromptTemplate:
    """Create a prompt template

     Creates a new prompt template with a unique name, category, and prompt content.

    Args:
        body (PromptTemplateInput):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )
