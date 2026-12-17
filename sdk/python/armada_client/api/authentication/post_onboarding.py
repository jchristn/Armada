from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.onboarding_request import OnboardingRequest
from ...models.onboarding_result import OnboardingResult


def _get_kwargs(
    *,
    body: OnboardingRequest,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/onboarding",
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> OnboardingResult:
    if response.status_code == 200:
        response_200 = OnboardingResult.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: OnboardingRequest,
) -> OnboardingResult:
    """Self-register a new user

    Args:
        body (OnboardingRequest):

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
    body: OnboardingRequest,
) -> OnboardingResult:
    """Self-register a new user

    Args:
        body (OnboardingRequest):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )
