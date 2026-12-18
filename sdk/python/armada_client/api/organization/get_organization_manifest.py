from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.manifest_export import ManifestExport
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    employee_id: str | Unset = UNSET,
    name: str | Unset = UNSET,
) -> dict[str, Any]:

    params: dict[str, Any] = {}

    params["employeeId"] = employee_id

    params["name"] = name

    params = {k: v for k, v in params.items() if v is not UNSET and v is not None}

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/organization/manifest",
        "params": params,
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> ManifestExport:
    if response.status_code == 200:
        response_200 = ManifestExport.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    employee_id: str | Unset = UNSET,
    name: str | Unset = UNSET,
) -> ManifestExport:
    """Export the organization as a manifest

     Writes the employees the caller may see, or the subtree below one, as an organization manifest (YAML
    in Text): executives, employees, managers, duties, instructions, routing by captain and login name,
    and authority as requests. Built-in employees are named only as managers. Never writes secrets,
    secret grants, people or ids. See docs/ORG_MANIFESTS.md.

    Args:
        employee_id (str | Unset): Employee id or name at the top; omit for everyone
        name (str | Unset): Name written in the manifest

    """

    return client.call(
        _get_kwargs(
            employee_id=employee_id,
            name=name,
        ),
        _parse_response,
    )


async def asyncio(
    *,
    client: ArmadaClient,
    employee_id: str | Unset = UNSET,
    name: str | Unset = UNSET,
) -> ManifestExport:
    """Export the organization as a manifest

     Writes the employees the caller may see, or the subtree below one, as an organization manifest (YAML
    in Text): executives, employees, managers, duties, instructions, routing by captain and login name,
    and authority as requests. Built-in employees are named only as managers. Never writes secrets,
    secret grants, people or ids. See docs/ORG_MANIFESTS.md.

    Args:
        employee_id (str | Unset): Employee id or name at the top; omit for everyone
        name (str | Unset): Name written in the manifest

    """

    return await client.call_async(
        _get_kwargs(
            employee_id=employee_id,
            name=name,
        ),
        _parse_response,
    )
