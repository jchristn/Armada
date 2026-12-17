from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.enumeration_result_of_model_profile import EnumerationResultOfModelProfile
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    tenant_id: str | Unset = UNSET,
    runtime: str | Unset = UNSET,
    provider: str | Unset = UNSET,
    model: str | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
) -> dict[str, Any]:

    params: dict[str, Any] = {}

    params["tenantId"] = tenant_id

    params["runtime"] = runtime

    params["provider"] = provider

    params["model"] = model

    params["maxResults"] = max_results

    params["skip"] = skip

    params["continuationToken"] = continuation_token

    params = {k: v for k, v in params.items() if v is not UNSET and v is not None}

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/model-profiles",
        "params": params,
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> EnumerationResultOfModelProfile:
    if response.status_code == 200:
        response_200 = EnumerationResultOfModelProfile.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    tenant_id: str | Unset = UNSET,
    runtime: str | Unset = UNSET,
    provider: str | Unset = UNSET,
    model: str | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
) -> EnumerationResultOfModelProfile:
    """List model profiles

     One page of model profiles (the model as served: runtime, provider, model and served context),
    newest first, without their revisions. A global admin sees every tenant; everyone else sees their
    own tenant. Profiles are advisory: they do not set a captain's tier or change routing.

    Args:
        tenant_id (str | Unset): Tenant filter (global admins only; ignored otherwise)
        runtime (str | Unset): Runtime filter (case-insensitive), for example ClaudeCode or Mux
        provider (str | Unset): Provider filter (case-insensitive), for example Ollama
        model (str | Unset): Only models whose name contains this text (case-insensitive)
        max_results (int | Unset): Most records to return, 1 to 1000 (default 100)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same

    """

    return client.call(
        _get_kwargs(
            tenant_id=tenant_id,
            runtime=runtime,
            provider=provider,
            model=model,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
        ),
        _parse_response,
    )


async def asyncio(
    *,
    client: ArmadaClient,
    tenant_id: str | Unset = UNSET,
    runtime: str | Unset = UNSET,
    provider: str | Unset = UNSET,
    model: str | Unset = UNSET,
    max_results: int | Unset = UNSET,
    skip: int | Unset = UNSET,
    continuation_token: str | Unset = UNSET,
) -> EnumerationResultOfModelProfile:
    """List model profiles

     One page of model profiles (the model as served: runtime, provider, model and served context),
    newest first, without their revisions. A global admin sees every tenant; everyone else sees their
    own tenant. Profiles are advisory: they do not set a captain's tier or change routing.

    Args:
        tenant_id (str | Unset): Tenant filter (global admins only; ignored otherwise)
        runtime (str | Unset): Runtime filter (case-insensitive), for example ClaudeCode or Mux
        provider (str | Unset): Provider filter (case-insensitive), for example Ollama
        model (str | Unset): Only models whose name contains this text (case-insensitive)
        max_results (int | Unset): Most records to return, 1 to 1000 (default 100)
        skip (int | Unset): Records to pass over from the start of the list (default 0). Not with
            continuationToken
        continuation_token (str | Unset): ContinuationToken of the previous page, to read the page
            after it. Keep every filter and the order the same

    """

    return await client.call_async(
        _get_kwargs(
            tenant_id=tenant_id,
            runtime=runtime,
            provider=provider,
            model=model,
            max_results=max_results,
            skip=skip,
            continuation_token=continuation_token,
        ),
        _parse_response,
    )
