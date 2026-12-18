from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.office_member import OfficeMember
from ...models.office_member_request import OfficeMemberRequest
from ...types import UNSET, Unset


def _get_kwargs(
    id: str,
    user_id: str,
    *,
    body: OfficeMemberRequest | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "put",
        "url": "/api/v1/executives/{id}/members/{user_id}".format(
            id=quote(str(id), safe=""),
            user_id=quote(str(user_id), safe=""),
        ),
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> OfficeMember:
    if response.status_code == 200:
        response_200 = OfficeMember.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    user_id: str,
    *,
    client: ArmadaClient,
    body: OfficeMemberRequest | Unset = UNSET,
) -> OfficeMember:
    """Add or change a member of an office

     Lets a person of the tenant talk to the executive and read the conversations shared in its office,
    or changes whether the person may approve. The executive's owner or a tenant admin.

    Args:
        id (str): Executive ID (emp_ prefix)
        user_id (str): User ID (usr_ prefix)
        body (OfficeMemberRequest | Unset):

    """

    return client.call(
        _get_kwargs(
            id=id,
            user_id=user_id,
            body=body,
        ),
        _parse_response,
    )


async def asyncio(
    id: str,
    user_id: str,
    *,
    client: ArmadaClient,
    body: OfficeMemberRequest | Unset = UNSET,
) -> OfficeMember:
    """Add or change a member of an office

     Lets a person of the tenant talk to the executive and read the conversations shared in its office,
    or changes whether the person may approve. The executive's owner or a tenant admin.

    Args:
        id (str): Executive ID (emp_ prefix)
        user_id (str): User ID (usr_ prefix)
        body (OfficeMemberRequest | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            user_id=user_id,
            body=body,
        ),
        _parse_response,
    )
