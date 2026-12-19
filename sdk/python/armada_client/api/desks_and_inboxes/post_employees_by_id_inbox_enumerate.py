from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.employee_inbox_enumerate_request import EmployeeInboxEnumerateRequest
from ...models.enumeration_result_of_employee_inbox_item import EnumerationResultOfEmployeeInboxItem
from ...models.post_employees_by_id_inbox_enumerate_kind import PostEmployeesByIdInboxEnumerateKind
from ...models.post_employees_by_id_inbox_enumerate_state import PostEmployeesByIdInboxEnumerateState
from ...models.post_employees_by_id_inbox_enumerate_urgency import PostEmployeesByIdInboxEnumerateUrgency
from ...types import UNSET, Unset


def _get_kwargs(
    id: str,
    *,
    body: EmployeeInboxEnumerateRequest | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    state: PostEmployeesByIdInboxEnumerateState | Unset = UNSET,
    kind: PostEmployeesByIdInboxEnumerateKind | Unset = UNSET,
    urgency: PostEmployeesByIdInboxEnumerateUrgency | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    params: dict[str, Any] = {}

    params["maxResults"] = max_results

    params["skip"] = skip

    params["continuationToken"] = continuation_token

    json_state: str | Unset = UNSET
    if not isinstance(state, Unset):
        json_state = state.value

    params["state"] = json_state

    json_kind: str | Unset = UNSET
    if not isinstance(kind, Unset):
        json_kind = kind.value

    params["kind"] = json_kind

    json_urgency: str | Unset = UNSET
    if not isinstance(urgency, Unset):
        json_urgency = urgency.value

    params["urgency"] = json_urgency

    params = {k: v for k, v in params.items() if v is not UNSET and v is not None}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/employees/{id}/inbox/enumerate".format(
            id=quote(str(id), safe=""),
        ),
        "params": params,
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> EnumerationResultOfEmployeeInboxItem:
    if response.status_code == 200:
        response_200 = EnumerationResultOfEmployeeInboxItem.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    body: EmployeeInboxEnumerateRequest | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    state: PostEmployeesByIdInboxEnumerateState | Unset = UNSET,
    kind: PostEmployeesByIdInboxEnumerateKind | Unset = UNSET,
    urgency: PostEmployeesByIdInboxEnumerateUrgency | Unset = UNSET,
) -> EnumerationResultOfEmployeeInboxItem:
    """Enumerate an employee's inbox

     One page of what was filed for an employee: notes, assignments, consult tickets, finding notices,
    escalations and their answers, completion notices, and the place of each message a person sent it
    (the message itself stays in its conversation). Open items (Pending and Delivered) by default,
    urgent first and then oldest first; State lists the items in one state instead, newest first. Kind
    and Urgency filter. Query string values override the body.

    Args:
        id (str): Employee ID (emp_ prefix) or name
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        state (PostEmployeesByIdInboxEnumerateState | Unset): Filter: state
        kind (PostEmployeesByIdInboxEnumerateKind | Unset): Filter: kind
        urgency (PostEmployeesByIdInboxEnumerateUrgency | Unset): Filter: urgency
        body (EmployeeInboxEnumerateRequest | Unset):

    """

    return client.call(
        _get_kwargs(
            id=id,
            body=body,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            state=state,
            kind=kind,
            urgency=urgency,
        ),
        _parse_response,
    )


async def asyncio(
    id: str,
    *,
    client: ArmadaClient,
    body: EmployeeInboxEnumerateRequest | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    state: PostEmployeesByIdInboxEnumerateState | Unset = UNSET,
    kind: PostEmployeesByIdInboxEnumerateKind | Unset = UNSET,
    urgency: PostEmployeesByIdInboxEnumerateUrgency | Unset = UNSET,
) -> EnumerationResultOfEmployeeInboxItem:
    """Enumerate an employee's inbox

     One page of what was filed for an employee: notes, assignments, consult tickets, finding notices,
    escalations and their answers, completion notices, and the place of each message a person sent it
    (the message itself stays in its conversation). Open items (Pending and Delivered) by default,
    urgent first and then oldest first; State lists the items in one state instead, newest first. Kind
    and Urgency filter. Query string values override the body.

    Args:
        id (str): Employee ID (emp_ prefix) or name
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        state (PostEmployeesByIdInboxEnumerateState | Unset): Filter: state
        kind (PostEmployeesByIdInboxEnumerateKind | Unset): Filter: kind
        urgency (PostEmployeesByIdInboxEnumerateUrgency | Unset): Filter: urgency
        body (EmployeeInboxEnumerateRequest | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            state=state,
            kind=kind,
            urgency=urgency,
        ),
        _parse_response,
    )
