from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.black_box_section_result import BlackBoxSectionResult


def _get_kwargs(
    id: str,
    section: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/blackbox/{id}/sections/{section}".format(
            id=quote(str(id), safe=""),
            section=quote(str(section), safe=""),
        ),
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> BlackBoxSectionResult:
    if response.status_code == 200:
        response_200 = BlackBoxSectionResult.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    section: str,
    *,
    client: ArmadaClient,
) -> BlackBoxSectionResult:
    """Get one section of a black box record

     One record section: Subject, Status, Site, Mechanism, Classification, Workspace, Conflict, Scope,
    Configuration, Attempts, Evidence, Analysis, Related, Voyage, Redaction or Truncation (case-
    insensitive). The returned record carries only that section (other sections null). 400
    InvalidArgument (field section) for any other name.

    Args:
        id (str): Black box entry ID (bbx_ prefix)
        section (str): Section name

    """

    return client.call(
        _get_kwargs(
            id=id,
            section=section,
        ),
        _parse_response,
    )


async def asyncio(
    id: str,
    section: str,
    *,
    client: ArmadaClient,
) -> BlackBoxSectionResult:
    """Get one section of a black box record

     One record section: Subject, Status, Site, Mechanism, Classification, Workspace, Conflict, Scope,
    Configuration, Attempts, Evidence, Analysis, Related, Voyage, Redaction or Truncation (case-
    insensitive). The returned record carries only that section (other sections null). 400
    InvalidArgument (field section) for any other name.

    Args:
        id (str): Black box entry ID (bbx_ prefix)
        section (str): Section name

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            section=section,
        ),
        _parse_response,
    )
