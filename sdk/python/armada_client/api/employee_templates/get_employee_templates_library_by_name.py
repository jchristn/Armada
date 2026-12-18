from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.employee_template_library_entry import EmployeeTemplateLibraryEntry


def _get_kwargs(
    name: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/employee-templates/library/{name}".format(
            name=quote(str(name), safe=""),
        ),
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> EmployeeTemplateLibraryEntry:
    if response.status_code == 200:
        response_200 = EmployeeTemplateLibraryEntry.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    name: str,
    *,
    client: ArmadaClient,
) -> EmployeeTemplateLibraryEntry:
    """Get a library template

     One library role with its whole file (Markdown).

    Args:
        name (str): Library name, for example software-engineer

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
) -> EmployeeTemplateLibraryEntry:
    """Get a library template

     One library role with its whole file (Markdown).

    Args:
        name (str): Library name, for example software-engineer

    """

    return await client.call_async(
        _get_kwargs(
            name=name,
        ),
        _parse_response,
    )
