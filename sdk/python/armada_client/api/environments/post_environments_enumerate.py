from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.deployment_environment_query import DeploymentEnvironmentQuery
from ...models.enumeration_result_of_deployment_environment import EnumerationResultOfDeploymentEnvironment
from ...models.post_environments_enumerate_kind import PostEnvironmentsEnumerateKind
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    body: DeploymentEnvironmentQuery | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    vessel_id: str | Unset = UNSET,
    kind: PostEnvironmentsEnumerateKind | Unset = UNSET,
    is_default: bool | Unset = UNSET,
    active: bool | Unset = UNSET,
    search: str | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    params: dict[str, Any] = {}

    params["maxResults"] = max_results

    params["skip"] = skip

    params["continuationToken"] = continuation_token

    params["vesselId"] = vessel_id

    json_kind: str | Unset = UNSET
    if not isinstance(kind, Unset):
        json_kind = kind.value

    params["kind"] = json_kind

    params["isDefault"] = is_default

    params["active"] = active

    params["search"] = search

    params = {k: v for k, v in params.items() if v is not UNSET and v is not None}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/environments/enumerate",
        "params": params,
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> EnumerationResultOfDeploymentEnvironment:
    if response.status_code == 200:
        response_200 = EnumerationResultOfDeploymentEnvironment.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: DeploymentEnvironmentQuery | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    vessel_id: str | Unset = UNSET,
    kind: PostEnvironmentsEnumerateKind | Unset = UNSET,
    is_default: bool | Unset = UNSET,
    active: bool | Unset = UNSET,
    search: str | Unset = UNSET,
) -> EnumerationResultOfDeploymentEnvironment:
    """Enumerate environments

     Paginated environment enumeration using a JSON body and optional querystring overrides.

    Args:
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        vessel_id (str | Unset): Filter: vesselId
        kind (PostEnvironmentsEnumerateKind | Unset): Filter: kind
        is_default (bool | Unset): Filter: isDefault
        active (bool | Unset): Filter: active
        search (str | Unset): Filter: search
        body (DeploymentEnvironmentQuery | Unset):

    """

    return client.call(
        _get_kwargs(
            body=body,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            vessel_id=vessel_id,
            kind=kind,
            is_default=is_default,
            active=active,
            search=search,
        ),
        _parse_response,
    )


async def asyncio(
    *,
    client: ArmadaClient,
    body: DeploymentEnvironmentQuery | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
    vessel_id: str | Unset = UNSET,
    kind: PostEnvironmentsEnumerateKind | Unset = UNSET,
    is_default: bool | Unset = UNSET,
    active: bool | Unset = UNSET,
    search: str | Unset = UNSET,
) -> EnumerationResultOfDeploymentEnvironment:
    """Enumerate environments

     Paginated environment enumeration using a JSON body and optional querystring overrides.

    Args:
        max_results (int | Unset): Most records to return, 1 to 1000 (default 10)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same
        vessel_id (str | Unset): Filter: vesselId
        kind (PostEnvironmentsEnumerateKind | Unset): Filter: kind
        is_default (bool | Unset): Filter: isDefault
        active (bool | Unset): Filter: active
        search (str | Unset): Filter: search
        body (DeploymentEnvironmentQuery | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
            vessel_id=vessel_id,
            kind=kind,
            is_default=is_default,
            active=active,
            search=search,
        ),
        _parse_response,
    )
